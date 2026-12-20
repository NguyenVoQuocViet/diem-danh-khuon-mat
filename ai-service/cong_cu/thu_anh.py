import base64
import sys

import requests

duong_dan = sys.argv[1]
che_do = sys.argv[2] if len(sys.argv) > 2 else "attendance"

with open(duong_dan, "rb") as f:
    chuoi = base64.b64encode(f.read()).decode()

tra_ve = requests.post("http://127.0.0.1:8001/detect", json={"image_base64": chuoi, "mode": che_do}, timeout=120)
print("HTTP", tra_ve.status_code)
if tra_ve.status_code != 200:
    print(tra_ve.json())
else:
    for i, mat in enumerate(tra_ve.json(), 1):
        print(f"Mặt {i}: bbox={mat['bbox']} Confidence={mat['confidence']} Quality Score={mat['quality']['score']} "
              f"vector={len(mat['vector'])} chiều, 5 số đầu={mat['vector'][:5]}")
