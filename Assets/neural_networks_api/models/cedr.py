from transformers import pipeline
from typing import List, Dict, Any, cast
from .base import AIModel


class EmotionsModel(AIModel):
    TASK = "text-classification"
    MODEL_NAME = "cointegrated/rubert-tiny2-cedr-emotion-detection"
    
    def _load_pipeline(self):
        return pipeline(
            task=self.TASK,
            model=self.MODEL_NAME
            )
    
    def predict(self, prompt: str) -> List[Dict[str, float]]:
        if not (text := prompt.strip()):
            return []

        results = cast(list[dict[str, Any]], self.pipeline(text, top_k=None))
        
        return [
            {"emotion": r["label"], "score": round(r["score"], 4)}
            for r in results
        ]
        
