from pydantic import BaseModel, Field
from typing import List, Literal

class ChatMessage(BaseModel):
    role: Literal["system", "user", "assistant"]
    content: str

class ChatRequest(BaseModel):
    messages: List[ChatMessage]
    model: str = "darkidol"
    max_tokens: int = Field(2048, ge=1, le=32768)
    temperature: float = Field(0.8, ge=0.0, le=2.0)
    top_p: float = Field(0.9, ge=0.0, le=1.0)

class EmotionsRequest(BaseModel):
    text: str
    model: str = "cedr"