from fastapi import FastAPI, HTTPException
from pydantic import BaseModel
from transformers import AutoTokenizer, AutoModelForMaskedLM
import torch
import math
import re
import logging
import traceback
import random

# ══════════════════════════════════════════════
# LOGGING AYARLARI
# ══════════════════════════════════════════════
logging.basicConfig(
    level=logging.INFO,
    format='%(asctime)s - %(name)s - %(levelname)s - %(message)s'
)
logger = logging.getLogger(__name__)

app = FastAPI(title="TestFlow AI Detector - CodeBERT Only")

# ══════════════════════════════════════════════
# MODEL: CodeBERT (MLM)
# ══════════════════════════════════════════════
print("=" * 50)
print("[1/1] CodeBERT (MLM) yükleniyor...")
CODEBERT_NAME = "microsoft/codebert-base-mlm"
cb_tokenizer = AutoTokenizer.from_pretrained(CODEBERT_NAME)
cb_model = AutoModelForMaskedLM.from_pretrained(CODEBERT_NAME)
cb_model.eval()
print("[1/1] CodeBERT hazır!")
print("=" * 50)
print("Sistem hazır!")

# ══════════════════════════════════════════════
# REQUEST MODEL
# ══════════════════════════════════════════════
class CodeRequest(BaseModel):
    code: str

# ══════════════════════════════════════════════
# YARDIMCI FONKSİYONLAR
# ══════════════════════════════════════════════
def has_turkish(text: str) -> bool:
    """Orijinal kodda Türkçe karakter var mı kontrol eder."""
    return bool(re.search(r'[ğüşöçıİĞÜŞÖÇ]', text))

def has_comments(code: str) -> bool:
    """Kodda yorum satırı (# veya docstring) var mı kontrol eder."""
    has_single = bool(re.search(r'#\s*.+$', code, re.MULTILINE))
    has_docstring = '"""' in code or "'''" in code
    return has_single or has_docstring

def clean_code_for_codebert(code: str) -> str:
    """CodeBERT için kodu hazırlar. Yorumları ve string'leri temizler."""
    code = re.sub(r'"""[\s\S]*?"""', '""""""', code)
    code = re.sub(r"'''[\s\S]*?'''", "''''''", code)
    code = re.sub(r'#.*$', '', code, flags=re.MULTILINE)
    code = re.sub(r'"[a-zA-Z0-9_ ]*"', '"STR"', code)
    code = re.sub(r"'[a-zA-Z0-9_ ]*'", "'STR'", code)
    lines = [line for line in code.split('\n') if line.strip()]
    return '\n'.join(lines)

# ══════════════════════════════════════════════
# KATMAN 1: CodeBERT Analizi (Pseudo-Perplexity)
# ══════════════════════════════════════════════
def analyze_with_codebert(code: str) -> dict:
    cleaned = clean_code_for_codebert(code)
    is_turkish = has_turkish(code)

    if len(cleaned.strip()) < 10:
        return {"perplexity": 0, "ai_score": 0, "tokens": 0, "is_turkish": is_turkish}

    inputs = cb_tokenizer(cleaned, return_tensors="pt", truncation=True, max_length=512)
    input_ids = inputs["input_ids"]
    token_count = input_ids.size(1)

    if token_count <= 2:
        return {"perplexity": 0, "ai_score": 0, "tokens": token_count, "is_turkish": is_turkish}

    inner_indices = list(range(1, token_count - 1))
    if len(inner_indices) > 50:
        random.seed(42)
        inner_indices = sorted(random.sample(inner_indices, 50))

    all_masked = input_ids.repeat(len(inner_indices), 1)
    originals = []
    for idx, pos in enumerate(inner_indices):
        originals.append(all_masked[idx, pos].item())
        all_masked[idx, pos] = cb_tokenizer.mask_token_id

    total_loss = 0.0
    valid_tokens = 0

    with torch.no_grad():
        outputs = cb_model(all_masked)
        for idx, pos in enumerate(inner_indices):
            log_probs = torch.nn.functional.log_softmax(outputs.logits[idx, pos], dim=0)
            total_loss += -log_probs[originals[idx]].item()
            valid_tokens += 1

    if valid_tokens == 0:
        return {"perplexity": 0, "ai_score": 0, "tokens": token_count, "is_turkish": is_turkish}

    avg_loss = total_loss / valid_tokens
    perplexity = math.exp(min(avg_loss, 100))

    # ══════════════════════════════════════════════
    # PERPLEXITY → AI SKORU (KALİBRASYON)
    # ══════════════════════════════════════════════
    if is_turkish:
        if perplexity <= 2.5:
            ai_score = min(100.0, 80 + (2.5 - perplexity) * 40)
        elif perplexity <= 4.0:
            ai_score = max(15.0, 80 - (perplexity - 2.5) * 43)
        else:
            ai_score = max(0.0, 15 - (perplexity - 4.0) * 5)
    else:
        if perplexity <= 2.5:
            ai_score = min(100.0, 85.0)
        elif perplexity <= 3.0:
            ai_score = max(55.0, 85 - (perplexity - 2.5) * 60)
        elif perplexity <= 3.5:
            ai_score = max(35.0, 55 - (perplexity - 3.0) * 40)
        elif perplexity <= 4.2:
            ai_score = max(5.0, 35 - (perplexity - 3.5) * 43)
        else:
            ai_score = max(0.0, 5 - (perplexity - 4.2) * 3)

    return {
        "perplexity": round(perplexity, 4),
        "ai_score": round(max(0, min(100, ai_score)), 2),
        "tokens": token_count,
        "is_turkish": is_turkish
    }

# ══════════════════════════════════════════════
# API ENDPOINTS
# ══════════════════════════════════════════════
@app.post("/analyze")
async def analyze(request: CodeRequest):
    """Tek katmanlı CodeBERT AI tespit endpoint'i."""
    code_input = request.code.replace('\r\n', '\n').replace('\r', '\n')

    if len(code_input.strip()) < 20:
        raise HTTPException(status_code=400, detail="Kod en az 20 karakter olmalı")

    try:
        logger.info(f"Analiz başlatılıyor. Kod uzunluğu: {len(code_input)} karakter")
        cb = analyze_with_codebert(code_input)
        logger.info(f"CodeBERT: PPL={cb['perplexity']}, AI Score={cb['ai_score']}")

        # Karar eşikleri (CodeBERT skoru üzerinden)
        score = cb["ai_score"]
        if score >= 55:
            label = "AI_GENERATED"
            confidence = "high"
            message = "Kodun yapay zeka tarafından üretilmiş olma olasılığı yüksek"
        elif score >= 30:
            label = "UNCERTAIN"
            confidence = "medium"
            message = "Kesin yorum yapılamıyor, manuel inceleme önerilir"
        else:
            label = "HUMAN"
            confidence = "high"
            message = "Kodun insan tarafından yazıldığı değerlendirilmektedir"

        return {
            "success": True,
            "final_score": score,
            "label": label,
            "confidence": confidence,
            "message": message,
            "method": "CodeBERT Perplexity Analizi (Tek Katman)",
            "codebert": cb
        }

    except Exception as e:
        logger.error(f"Analiz hatası: {str(e)}")
        logger.error(traceback.format_exc())
        raise HTTPException(status_code=500, detail=f"Kod analiz edilemedi: {str(e)}")

@app.get("/health")
async def health():
    """Servis sağlık kontrolü"""
    return {
        "status": "ok",
        "models": {"codebert": CODEBERT_NAME},
        "layers": ["CodeBERT (Perplexity)"]
    }

if __name__ == "__main__":
    import uvicorn
    uvicorn.run(app, host="0.0.0.0", port=8001)