from typing import Any, Dict, Type, cast, Optional
from datetime import datetime, timezone
from asyncio import Task, create_task, get_event_loop, get_running_loop
from core.executors import load_executor, infer_executor
from .base import AIModel
from .protocols import AIModelProtocol

_UTC_NOW = lambda: datetime.now(timezone.utc)

class ModelFactory:
    def __init__(self):
        self._instances: Dict[str, ModelFactory._ModelProxy] = {}
    
    class _ModelProxy:
        __slots__ = ("_model_class", "instance_id", "_model", "last_used", "_loading_task")
        
        def __init__(self, model_class: Type[AIModel], instance_id: str):
            self._model_class = model_class
            self.instance_id = instance_id
            self._model: Optional[AIModel] = None
            self.last_used = _UTC_NOW()
            self._loading_task: Optional[Task] = None
        
        async def _ensure_loaded(self):
            if self._model is not None:
                self.last_used = _UTC_NOW()
                return
            
            if self._loading_task is None:
                self._loading_task = create_task(
                    self._load_in_background()
                )
            
            try:
                self._model = await self._loading_task
            except Exception as e:
                self._loading_task = None
                raise RuntimeError(f"Не удалось загрузить модель '{self.instance_id}': {e}")
            finally:
                self._loading_task = None
            
            self.last_used = _UTC_NOW()
        
        async def _load_in_background(self) -> AIModel:
                return await get_event_loop().run_in_executor(
                    load_executor, self._model_class
                )
        
        async def predict_async(self, input_data: Any, **kwargs) -> Any:
            await self._ensure_loaded()
            if self._model:
                self.last_used = _UTC_NOW()
                return await get_running_loop().run_in_executor(
                    infer_executor,
                    lambda: self._model.predict(input_data, **kwargs) # type: ignore
                    )
        
        def unload(self):
            if self._model:
                self._model.unload()
                self._model = None
        
        def __getattr__(self, name):
            if self._model is None:
                raise RuntimeError(f"Модель {self.instance_id} не загружена")
            return getattr(self._model, name)
        
        def __repr__(self) -> str:
            status = "loaded" if self._model else "unloaded"
            age = (_UTC_NOW() - self.last_used).total_seconds()
            return f"<ModelProxy:{self.instance_id} [{status}, idle={age:.0f}s]>"
    
    def create(self, model_class: Type, instance_id: Optional[str] = None) -> AIModelProtocol:
        instance_id = instance_id or model_class.__name__.lower()
        
        if instance_id not in self._instances:
            self._instances[instance_id] = self._ModelProxy(model_class, instance_id)
        return cast(AIModelProtocol, self._instances[instance_id])
    
    def get(self, instance_id: str) -> AIModelProtocol:
        if instance_id not in self._instances:
            raise ValueError(f"Инстанс не найден: {instance_id}")
        
        self._instances[instance_id].last_used = _UTC_NOW()
        return cast(AIModelProtocol, self._instances[instance_id])
    
    def unload(self, instance_id: str):
        if instance_id in self._instances:
            proxy = self._instances[instance_id]
            proxy.unload()
    
    def auto_unload(self, timeout: int = 1800) -> int:
        now = _UTC_NOW()
        unloaded = 0
        for proxy in self._instances.values():
            if (now - proxy.last_used).total_seconds() > timeout:
                proxy.unload()
                unloaded += 1
        return unloaded
    
    def list_models(self) -> list[dict]:
        now = _UTC_NOW()
        return [
            {
                "id": id,
                "loaded": proxy._model is not None,
                "last_used_seconds_ago": round((now - proxy.last_used).total_seconds()),
                "status": "loaded" if proxy._model else "unloaded",
            }
            for id, proxy in self._instances.items()
        ]
