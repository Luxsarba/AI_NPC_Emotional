from fastapi import APIRouter
from core.registry import factory
import psutil
import torch

router = APIRouter(prefix="", tags=["info"])

@router.get("/health")
async def health():
    vram = torch.cuda.memory_allocated() / 1024**3 if torch.cuda.is_available() else 0
    return {
        "status": "alive",
        "gpu_vram_gb": round(vram, 2),
        "cpu_percent": psutil.cpu_percent(),
        "memory_percent": psutil.virtual_memory().percent,
    }
    
@router.get("/models")
async def list_models():
    return {
        "available_models": list(factory._instances.keys()),
        "total": len(factory._instances)
    }
    