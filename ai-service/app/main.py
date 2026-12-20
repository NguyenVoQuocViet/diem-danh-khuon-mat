"""Dịch vụ nhận diện khuôn mặt (FastAPI).
"""
from contextlib import asynccontextmanager
from typing import Literal, Optional

from fastapi import FastAPI, HTTPException
from pydantic import BaseModel, Field

from app import cau_hinh
from app.xu_ly_anh import LoiAnh, khoi_dong_mo_hinh, xu_ly_khung_hinh


@asynccontextmanager
async def vong_doi(app: FastAPI):
    khoi_dong_mo_hinh()  # nạp mô hình 1 lần
    yield


app = FastAPI(title="Dịch vụ nhận diện khuôn mặt", lifespan=vong_doi)


class YeuCauNhanDien(BaseModel):
    image_base64: str
    mode: Literal["register", "attendance", "camera"]
    # .NET đọc từ bảng CauHinh
    min_confidence: Optional[float] = Field(default=None, ge=0, le=1)
    min_face_size: Optional[int] = Field(default=None, ge=20, le=1000)


@app.get("/health")
def kiem_tra():
    return {"status": "ok", "model": cau_hinh.MO_HINH, "detector": cau_hinh.DETECTOR,
            "model_version": cau_hinh.PHIEN_BAN_MO_HINH}


@app.post("/detect")
def nhan_dien(yeu_cau: YeuCauNhanDien):
    do_tin_cay = yeu_cau.min_confidence
    if do_tin_cay is None:
        do_tin_cay = cau_hinh.DO_TIN_CAY_TOI_THIEU
    kich_thuoc = yeu_cau.min_face_size
    if kich_thuoc is None:
        kich_thuoc = cau_hinh.KICH_THUOC_MAT_TOI_THIEU

    try:
        return xu_ly_khung_hinh(yeu_cau.image_base64, yeu_cau.mode, do_tin_cay, kich_thuoc)
    except LoiAnh as loi:
        raise HTTPException(status_code=422, detail=str(loi))
