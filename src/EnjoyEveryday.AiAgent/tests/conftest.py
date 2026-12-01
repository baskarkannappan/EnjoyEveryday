import os

# Disable server-to-server secret requirement during unit tests unless explicitly overridden
os.environ.setdefault("REQUIRE_SERVICE_AUTH", "false")
