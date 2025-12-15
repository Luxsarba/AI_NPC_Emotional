from fastapi import APIRouter, HTTPException
from api.schemas.request import EmotionsRequest
from core.registry import factory

router = APIRouter(prefix="/emotions", tags=["emotions"])

@router.post("")
async def predict_emotions(req: EmotionsRequest):
    model = factory.get(req.model)

    try:
        result = await model.predict_async(req.text)
        return {"emotions": result, "model": req.model}
    except Exception as e:
        raise HTTPException(500, str(e))