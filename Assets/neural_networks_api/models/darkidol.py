from typing import List, Dict, Any, cast
from transformers import pipeline, Pipeline
from .base import AIModel


class DarkIdolModel(AIModel):
    TASK = "text-generation"
    MODEL_NAME = "aifeifei798/DarkIdol-Llama-3.1-8B-Instruct-1.2-Uncensored"

    DEFAULT_GENERATION_KWARGS = {
        "max_new_tokens": 1024,
        "temperature": 0.8,
        "top_p": 0.9,
        "top_k": 40,
        "do_sample": True,
        "repetition_penalty": 1.1,
    }

    def _load_pipeline(self) -> Pipeline:
        return pipeline(
            task=self.TASK,
            model=self.MODEL_NAME,
            device_map="auto",
            torch_dtype="auto",
            trust_remote_code=True,
        )

    def predict(self, messages: List[Dict[str, str]], **generation_kwargs: Any) -> str:
        if not messages:
            return ""

        kwargs = {**self.DEFAULT_GENERATION_KWARGS, **generation_kwargs}

        raw_output = cast(List[Dict[str, Any]], self.pipeline(messages, **kwargs))

        generated = raw_output[0]["generated_text"]

        if isinstance(generated, list):
            for msg in reversed(generated):
                if msg.get("role") == "assistant":
                    return msg.get("content", "").strip()
            return ""

        return str(generated).strip()
    
    