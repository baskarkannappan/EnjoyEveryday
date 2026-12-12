import json
import logging
import re
from typing import Any, Optional, Type, List, Tuple
from pydantic import BaseModel
from fastapi import HTTPException
import httpx
from app.config import settings
from app.security.tenant_context import TenantContext
from app.security.rate_limiter import rate_limiter

logger = logging.getLogger("EnjoyEveryday.OpenAIProvider")

class OpenAIProvider:
    provider_id: str = "OpenAI"

    FALLBACK_MODELS: List[str] = [
        "gpt-4.1-mini",
        "gpt-4o-mini",
        "gpt-4o"
    ]

    def __init__(self):
        self._mock_handler = None
        self._working_model: Optional[str] = None

    def set_mock_handler(self, handler):
        self._mock_handler = handler

    async def _discover_latest_model(self, api_key: str) -> Optional[str]:
        """Queries OpenAI models endpoint and picks the newest fast mini chat model."""
        try:
            async with httpx.AsyncClient(timeout=5.0) as http:
                resp = await http.get(
                    "https://api.openai.com/v1/models",
                    headers={"Authorization": f"Bearer {api_key}"},
                )
                if resp.status_code != 200:
                    return None
                models = resp.json().get("data", [])
        except Exception as ex:
            logger.debug(f"OpenAI model discovery skipped: {ex}")
            return None

        excluded = ("audio", "realtime", "transcribe", "tts", "search", "image", "instruct", "embedding", "moderation")
        candidates: List[Tuple[Tuple[int, int, int], str]] = []
        for item in models:
            model_id = item.get("id", "")
            lower = model_id.lower()
            if not lower.startswith("gpt-") or "mini" not in lower or any(tok in lower for tok in excluded):
                continue
            ver_match = re.match(r"gpt-(\d+)(?:\.(\d+))?", lower)
            if not ver_match:
                continue
            major = int(ver_match.group(1))
            minor = int(ver_match.group(2) or 0)
            is_alias = 1 if lower.endswith("-mini") else 0
            candidates.append(((major, minor, is_alias), model_id))

        if not candidates:
            return None
        candidates.sort(key=lambda x: x[0], reverse=True)
        return candidates[0][1]

    async def generate_json(
        self,
        prompt: str,
        system_instruction: str,
        tenant_context: TenantContext,
        response_model: Optional[Type[BaseModel]] = None,
        model_name: Optional[str] = None,
        temperature: float = 0.4
    ) -> Any:
        if self._mock_handler:
            return await self._mock_handler(prompt, system_instruction, tenant_context, response_model)

        key = (tenant_context.openai_api_key or tenant_context.gemini_api_key or "").strip()
        if not key:
            raise HTTPException(status_code=401, detail="OpenAI API key is missing or not configured.")

        configured_model = settings.OPENAI_MODEL
        if not model_name and not self._working_model and configured_model.strip().lower() == "auto":
            discovered = await self._discover_latest_model(key)
            preferred_model = discovered or self.FALLBACK_MODELS[0]
            if discovered:
                logger.info(f"Auto-discovered latest fast OpenAI model: {discovered}")
        else:
            preferred_model = model_name or self._working_model or configured_model

        models_to_try = [preferred_model]
        for m in self.FALLBACK_MODELS:
            if m not in models_to_try:
                models_to_try.append(m)

        await rate_limiter.acquire_concurrency(tenant_context.tenant_id)
        last_error: Optional[Exception] = None

        try:
            headers = {
                "Authorization": f"Bearer {key}",
                "Content-Type": "application/json"
            }
            async with httpx.AsyncClient(timeout=settings.DEFAULT_TIMEOUT_SECONDS) as client:
                for current_model in models_to_try:
                    payload = {
                        "model": current_model,
                        "messages": [
                            {"role": "system", "content": system_instruction},
                            {"role": "user", "content": prompt}
                        ],
                        "response_format": {"type": "json_object"},
                        "temperature": temperature
                    }

                    response = await client.post("https://api.openai.com/v1/chat/completions", json=payload, headers=headers)

                    if response.status_code == 401:
                        raise HTTPException(status_code=401, detail="OpenAI API key is invalid or unauthorized.")
                    if response.status_code == 429:
                        raise HTTPException(status_code=429, detail="OpenAI rate limit exceeded.")
                    if response.status_code >= 400:
                        err_text = response.text
                        logger.warning(f"OpenAI model {current_model} failed ({response.status_code}): {err_text[:150]}")
                        last_error = HTTPException(status_code=502, detail=f"OpenAI error: {err_text}")
                        if response.status_code in (404, 500, 503):
                            continue
                        raise last_error

                    res_json = response.json()
                    raw_text = res_json["choices"][0]["message"]["content"]
                    data = json.loads(raw_text)
                    self._working_model = current_model
                    return data

            if isinstance(last_error, HTTPException):
                raise last_error
            raise HTTPException(status_code=502, detail="OpenAI failed across all configured models.")
        except json.JSONDecodeError as jde:
            logger.error(f"Failed to decode JSON from OpenAI: {jde}")
            raise HTTPException(status_code=502, detail="Invalid JSON returned from OpenAI.")
        finally:
            await rate_limiter.release_concurrency(tenant_context.tenant_id)

openai_provider = OpenAIProvider()
