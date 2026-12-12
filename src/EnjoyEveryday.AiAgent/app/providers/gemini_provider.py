import json
import asyncio
import hashlib
import logging
import re
from typing import Any, Optional, Type, List, Dict, Tuple
import httpx
from pydantic import BaseModel
from fastapi import HTTPException
from google import genai
from google.genai import types
from app.config import settings
from app.security.tenant_context import TenantContext
from app.security.rate_limiter import rate_limiter

logger = logging.getLogger("EnjoyEveryday.AIProvider")

class GeminiProvider:
    provider_id: str = "GoogleGemini"

    # Production models in order of priority (fast, accurate, cost-effective)
    FALLBACK_MODELS: List[str] = [
        "gemini-3.1-flash-lite",
        "gemini-2.5-flash",
        "gemini-2.0-flash",
        "gemini-1.5-flash"
    ]

    def __init__(self):
        self._mock_handler = None
        self._working_model: Optional[str] = None
        self._client_cache: Dict[str, genai.Client] = {}
        self._client_lock = asyncio.Lock()

    def set_mock_handler(self, handler):
        """Allows injecting a deterministic mock for unit/integration tests."""
        self._mock_handler = handler

    async def _get_client(self, api_key: str) -> genai.Client:
        """Retrieves or creates a cached genai.Client to avoid repeated TLS handshakes."""
        key_hash = hashlib.sha256(api_key.encode("utf-8")).hexdigest()
        if key_hash in self._client_cache:
            return self._client_cache[key_hash]

        async with self._client_lock:
            if key_hash not in self._client_cache:
                self._client_cache[key_hash] = genai.Client(api_key=api_key)
            return self._client_cache[key_hash]

    async def _discover_latest_model(self, api_key: str) -> Optional[str]:
        """Queries Gemini models endpoint and picks the newest fast flash/flash-lite model."""
        try:
            async with httpx.AsyncClient(timeout=5.0) as http:
                resp = await http.get(
                    "https://generativelanguage.googleapis.com/v1beta/models",
                    params={"key": api_key},
                )
                if resp.status_code != 200:
                    return None
                models = resp.json().get("models", [])
        except Exception as ex:
            logger.debug(f"Gemini model discovery skipped: {ex}")
            return None

        excluded = ("thinking", "pro", "tts", "audio", "image", "embedding", "aqa", "robotics", "computer-use", "customtools")
        candidates: List[Tuple[Tuple[int, int, int, int], str]] = []
        for item in models:
            if "generateContent" not in item.get("supportedGenerationMethods", []):
                continue
            name = item.get("name", "").removeprefix("models/")
            lower = name.lower()
            if "flash" not in lower or any(tok in lower for tok in excluded):
                continue
            ver_match = re.search(r"gemini-(\d+)(?:\.(\d+))?", lower)
            if not ver_match:
                continue
            major = int(ver_match.group(1))
            minor = int(ver_match.group(2) or 0)
            is_stable = 0 if ("preview" in lower or "exp" in lower) else 1
            is_lite = 1 if "flash-lite" in lower else 0
            candidates.append(((major, minor, is_stable, is_lite), name))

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
        # If mock handler is set (for testing without external network), use it
        if self._mock_handler:
            return await self._mock_handler(prompt, system_instruction, tenant_context, response_model)

        configured_model = settings.DEFAULT_MODEL
        if not model_name and not self._working_model and configured_model.strip().lower() == "auto":
            discovered = await self._discover_latest_model(tenant_context.gemini_api_key)
            preferred_model = discovered or self.FALLBACK_MODELS[0]
            if discovered:
                logger.info(f"Auto-discovered latest fast Gemini model: {discovered}")
        else:
            preferred_model = model_name or self._working_model or configured_model

        models_to_try = [preferred_model]
        for m in self.FALLBACK_MODELS:
            if m not in models_to_try:
                models_to_try.append(m)

        await rate_limiter.acquire_concurrency(tenant_context.tenant_id)
        client = await self._get_client(tenant_context.gemini_api_key)

        last_error = None
        try:
            for current_model in models_to_try:
                try:
                    config_args = {
                        "system_instruction": system_instruction,
                        "response_mime_type": "application/json",
                        "temperature": temperature,
                        "automatic_function_calling": types.AutomaticFunctionCallingConfig(disable=True),
                    }
                    if response_model is not None:
                        config_args["response_schema"] = response_model

                    config = types.GenerateContentConfig(**config_args)

                    response = await asyncio.wait_for(
                        client.aio.models.generate_content(
                            model=current_model,
                            contents=prompt,
                            config=config
                        ),
                        timeout=settings.DEFAULT_TIMEOUT_SECONDS
                    )

                    raw_text = response.text
                    if not raw_text or not raw_text.strip():
                        continue

                    clean_text = raw_text.strip()
                    if clean_text.startswith("```json"):
                        clean_text = clean_text[7:]
                    elif clean_text.startswith("```"):
                        clean_text = clean_text[3:]
                    if clean_text.endswith("```"):
                        clean_text = clean_text[:-3]
                    clean_text = clean_text.strip()

                    try:
                        data = json.loads(clean_text)
                    except json.JSONDecodeError as jde:
                        logger.error(f"Failed to decode JSON from Gemini ({current_model}): {jde}. Raw: {raw_text[:200]}")
                        continue

                    # Record verified working model for future requests
                    self._working_model = current_model
                    return data

                except asyncio.TimeoutError:
                    last_error = HTTPException(
                        status_code=504,
                        detail=f"AI generation timed out after {settings.DEFAULT_TIMEOUT_SECONDS} seconds."
                    )
                    break
                except Exception as model_err:
                    err_str = str(model_err)
                    logger.warning(f"Model {current_model} call failed: {err_str[:150]}")

                    if "API_KEY_INVALID" in err_str or ("400" in err_str and "key" in err_str.lower()):
                        raise HTTPException(status_code=401, detail="Provided AI API key is invalid or not authorized.")
                    if "RESOURCE_EXHAUSTED" in err_str or "429" in err_str:
                        raise HTTPException(status_code=429, detail="AI Provider quota or rate limit exceeded.")

                    last_error = model_err
                    retry_conditions = ["404", "NOT_FOUND", "not found", "503", "UNAVAILABLE", "unavailable", "500", "overloaded", "demand"]
                    if any(cond in err_str for cond in retry_conditions):
                        continue
                    else:
                        break

            if isinstance(last_error, HTTPException):
                raise last_error

            raise HTTPException(
                status_code=502,
                detail=f"AI provider error across models: {last_error}"
            )

        finally:
            await rate_limiter.release_concurrency(tenant_context.tenant_id)

gemini_provider = GeminiProvider()
