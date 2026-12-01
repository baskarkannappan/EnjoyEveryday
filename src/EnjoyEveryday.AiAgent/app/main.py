from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse
from fastapi.middleware.cors import CORSMiddleware
import time
import uuid
import logging
from app.config import settings
from app.api import api_router

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] [%(name)s] %(message)s"
)
logger = logging.getLogger("EnjoyEveryday.AiAgent")

app = FastAPI(
    title=settings.APP_NAME,
    version=settings.APP_VERSION,
    description="Production-ready early childhood education AI intelligence engine."
)

# CORS middleware restricted to trusted EnjoyEveryday portals and localhost development
allowed_origins = [
    "http://localhost:7003",
    "https://localhost:7003",
    "http://localhost:7004",
    "https://localhost:7004",
    "http://localhost:7005",
    "https://localhost:7005",
    "http://localhost:5074",
    "http://localhost:5075",
    "http://localhost:5076",
    "http://127.0.0.1:7003",
    "https://127.0.0.1:7003",
    "http://127.0.0.1:7004",
    "https://127.0.0.1:7004",
    "http://127.0.0.1:7005",
    "https://127.0.0.1:7005",
]
if settings.CORS_ALLOWED_ORIGINS:
    allowed_origins.extend(
        [origin.strip() for origin in settings.CORS_ALLOWED_ORIGINS.split(",") if origin.strip()]
    )

app.add_middleware(
    CORSMiddleware,
    allow_origins=allowed_origins,
    allow_credentials=True,
    allow_methods=["GET", "POST", "OPTIONS"],
    allow_headers=[
        "Content-Type",
        "Authorization",
        "X-Tenant-Api-Key",
        "X-OpenAI-Api-Key",
        "X-Tenant-Id",
        "X-Service-Token",
        "X-Correlation-Id",
    ],
)

@app.middleware("http")
async def correlation_and_metrics_middleware(request: Request, call_next):
    correlation_id = request.headers.get("X-Correlation-Id") or str(uuid.uuid4())
    start_time = time.time()

    response = await call_next(request)

    duration_ms = round((time.time() - start_time) * 1000, 2)
    response.headers["X-Correlation-Id"] = correlation_id
    response.headers["X-Response-Time-Ms"] = str(duration_ms)

    logger.info(f"{request.method} {request.url.path} -> {response.status_code} ({duration_ms}ms) [cid={correlation_id}]")
    return response

@app.get("/health")
async def health_check():
    return {
        "status": "healthy",
        "app": settings.APP_NAME,
        "version": settings.APP_VERSION,
        "defaultModel": settings.DEFAULT_MODEL
    }

# Register all modular routes
app.include_router(api_router)
