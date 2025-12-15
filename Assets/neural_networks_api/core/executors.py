from concurrent.futures import ThreadPoolExecutor

load_executor = ThreadPoolExecutor(max_workers=1, thread_name_prefix="model-loader")
infer_executor = ThreadPoolExecutor(max_workers=8, thread_name_prefix="inference")

def shutdown():
    load_executor.shutdown(wait=True)
    infer_executor.shutdown(wait=True)