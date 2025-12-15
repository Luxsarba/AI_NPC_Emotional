from models.factory import ModelFactory
from models.cedr import EmotionsModel
from models.darkidol import DarkIdolModel
from models.llama import LlamaModel

factory = ModelFactory()

factory.create(EmotionsModel, "cedr")
factory.create(DarkIdolModel, "darkidol")
factory.create(LlamaModel, "llama")
