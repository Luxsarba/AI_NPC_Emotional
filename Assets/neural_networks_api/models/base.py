from transformers import Pipeline
from functools import cached_property
from abc import ABC, abstractmethod
from typing import List, Dict, Any
from uuid import uuid4
import asyncio
import torch


class AIModel(ABC):
    TASK: Any
    MODEL_NAME: str
    
    def __init__(self):
        self.id = str(uuid4)
        self.device = 0 if torch.cuda.is_available() else -1
        self._pipeline = None 
    
    @cached_property
    def pipeline(self) -> Pipeline:
        if self._pipeline is None:
            self._pipeline = self._load_pipeline()
        return self._pipeline
    
    @abstractmethod
    def _load_pipeline(self) -> Pipeline:
        pass
    
    @abstractmethod
    def predict(self, *args, **kwargs) -> Any:
        pass
    
    async def predict_async(self, prompt: str, executor=None) -> List[Dict[str, float]]:
        loop = asyncio.get_running_loop()
        return await loop.run_in_executor(
            executor,
            self.predict,
            prompt
        )
    
    def unload(self):
        if self._pipeline_obj is not None:
            del self._pipeline_obj
            self._pipeline_obj = None
            if torch.cuda.is_available():
                torch.cuda.empty_cache()
                