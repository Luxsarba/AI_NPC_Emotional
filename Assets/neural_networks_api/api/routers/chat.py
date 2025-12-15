from fastapi import APIRouter, HTTPException
from api.schemas.request import ChatRequest
from core.registry import factory

router = APIRouter(prefix="/chat", tags=["chat"])

@router.post("/completions")
async def chat(req: ChatRequest):
    model = factory.get(req.model)

    messages = [m.dict() for m in req.messages]
    kwargs = {
        "max_new_tokens": req.max_tokens,
        "temperature": req.temperature,
        "top_p": req.top_p,
    }

    try:
        response = await model.predict_async(messages, **kwargs)
    except Exception as e:
        raise HTTPException(500, f"Модель упала: {e}")

    return {"response": response, "model": req.model}