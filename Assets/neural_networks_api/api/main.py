from fastapi import FastAPI
from contextlib import asynccontextmanager
from api.routers import chat, emotions, info
from core.registry import factory
import asyncio


@asynccontextmanager
async def lifespan(app: FastAPI):
    print("API запускается...")

    async def auto_unloader():
        while True:
            await asyncio.sleep(60)
            unloaded = factory.auto_unload(timeout=18000)
            if unloaded:
                print(f"Автовыгружено моделей: {unloaded}")

    asyncio.create_task(auto_unloader())
    yield
    print("API выключается...")


app = FastAPI(
    title="Neural API",
    version="1.0.0",
    lifespan=lifespan,
)

app.include_router(chat.router)
app.include_router(emotions.router)
app.include_router(info.router)
