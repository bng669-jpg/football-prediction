from fastapi import FastAPI

app = FastAPI(
    title="Football Prediction Engine",
    description="Statistical prediction engine for football matches.",
    version="0.1.0",
)


@app.get("/health")
async def health():
    return {"status": "ok"}
