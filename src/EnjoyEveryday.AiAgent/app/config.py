import os
from dataclasses import dataclass
from typing import Optional
from dotenv import load_dotenv

load_dotenv()

@dataclass(frozen=True)
class Settings:
    APP_NAME: str = "EnjoyEveryday AI Intelligence Engine"
    APP_VERSION: str = "2.0.0"
    DEBUG: bool = os.getenv("DEBUG", "false").lower() == "true"

    # Provider Selection & Configuration
    DEFAULT_PROVIDER: str = os.getenv("AI_PROVIDER", "GoogleGemini")
    DEFAULT_MODEL: str = os.getenv("AI_MODEL", os.getenv("GEMINI_MODEL", "gemini-3.1-flash-lite"))
    OPENAI_MODEL: str = os.getenv("OPENAI_MODEL", "gpt-4o-mini")
    DEFAULT_TIMEOUT_SECONDS: int = int(os.getenv("AI_TIMEOUT_SECONDS", os.getenv("GEMINI_TIMEOUT_SECONDS", "55")))
    MAX_RETRIES: int = int(os.getenv("AI_MAX_RETRIES", os.getenv("GEMINI_MAX_RETRIES", "2")))
    GEMINI_API_KEY: Optional[str] = os.getenv("GEMINI_API_KEY", None)
    OPENAI_API_KEY: Optional[str] = os.getenv("OPENAI_API_KEY", None)

    # Server-to-server security
    SERVICE_SECRET: Optional[str] = os.getenv("AI_SERVICE_SECRET", None)
    REQUIRE_SERVICE_AUTH: bool = os.getenv(
        "REQUIRE_SERVICE_AUTH",
        "false" if os.getenv("DEBUG", "false").lower() == "true" else "true"
    ).lower() == "true"
    CORS_ALLOWED_ORIGINS: str = os.getenv("CORS_ALLOWED_ORIGINS", "")

    # Rate limiting & bounds
    RATE_LIMIT_PER_MINUTE: int = int(os.getenv("RATE_LIMIT_PER_MINUTE", "60"))
    MAX_CONCURRENT_GENERATIONS: int = int(os.getenv("MAX_CONCURRENT_GENERATIONS", "10"))
    MAX_CANDIDATE_EXPERIENCES: int = 30
    MAX_EVIDENCE_MEMORIES: int = 40
    MAX_TEXT_INPUT_LENGTH: int = 10000

settings = Settings()
