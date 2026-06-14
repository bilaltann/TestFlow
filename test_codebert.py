import requests
import json

code = """import re
from decimal import Decimal, ROUND_HALF_UP

def validate_student_code(code):
    if not isinstance(code, str):
        raise TypeError("Kod metin olmalı")
    if not re.match(r"^OGR-20\d{2}-\d{3}$", code):
        raise ValueError("Öğrenci kod formatı hatalıdır")
    return True

def validate_student(student):
    required = {"code","name","active","scholarship_pct","completed_courses","balance","current_credits"}
    missing = required - set(student.keys())
    if missing:
        raise KeyError(f"Eksik öğrenci alanları: {sorted(missing)}")
    validate_student_code(student["code"])
    if not isinstance(student["active"], bool):
        raise TypeError("active bool olmalı")
    if student["scholarship_pct"] < 0 or student["scholarship_pct"] > 100:
        raise ValueError("Burs 0-100 arası olmalı")
    return True

def validate_course(course):
    required = {"code","name","credits","capacity","enrolled","prerequisites","slot","unit_fee"}
    missing = required - set(course.keys())
    if missing:
        raise KeyError(f"Eksik ders alanları: {sorted(missing)}")
    if course["credits"] <= 0:
        raise ValueError("Kredi pozitif olmalı")
    if course["unit_fee"] < 0:
        raise ValueError("Ücret negatif olamaz")
    return True

def has_time_conflict(existing, new_course):
    nd, ns, ne = new_course["slot"]
    for c in existing:
        d, s, e = c["slot"]
        if d == nd and ns < e and s < ne:
            return True
    return False

def calculate_tuition(credits, unit_fee, scholarship_pct, fixed_fee=0):
    if credits <= 0:
        raise ValueError("Kredi pozitif olmalı")
    if unit_fee < 0:
        raise ValueError("Ücret negatif olamaz")
    if scholarship_pct < 0 or scholarship_pct > 100:
        raise ValueError("Burs 0-100 arası olmalı")
    c = Decimal(str(credits))
    u = Decimal(str(unit_fee))
    s = Decimal(str(scholarship_pct))
    f = Decimal(str(fixed_fee))
    total = c * u * (Decimal("1") - s / Decimal("100")) + f
    return float(total.quantize(Decimal("0.01"), rounding=ROUND_HALF_UP))

def process_enrollment(student, course, selected_courses=None, fixed_fee=0):
    if selected_courses is None:
        selected_courses = []
    validate_student(student)
    validate_course(course)
    if not student["active"]:
        raise PermissionError("Pasif öğrenci kayıt yapamaz")
    if student["balance"] > 0:
        raise ValueError("Borçlu öğrenci kayıt yapamaz")
    if course["enrolled"] >= course["capacity"]:
        raise OverflowError("Ders kapasitesi doludur")
    completed = set(student["completed_courses"])
    missing = [p for p in course["prerequisites"] if p not in completed]
    if missing:
        raise PermissionError(f"Ön koşul eksik: {missing}")
    if course["code"] in completed:
        raise ValueError("Geçilen ders tekrar alınamaz")
    if course["code"] in [s["code"] for s in selected_courses]:
        raise ValueError("Ders zaten seçili")
    if has_time_conflict(selected_courses, course):
        raise ValueError("Saat çakışması var")
    total_credits = student["current_credits"] + sum(s["credits"] for s in selected_courses) + course["credits"]
    if total_credits > 30:
        raise OverflowError("30 kredi sınırı aşıldı")
    tuition = calculate_tuition(course["credits"], course["unit_fee"], student["scholarship_pct"], fixed_fee)
    return {"status":"accepted","student_code":student["code"],"course_code":course["code"],
            "total_credits":total_credits,"tuition":tuition}
"""

payload = {
    "code": code,
    "language": "python"
}

try:
    res = requests.post("http://localhost:8001/analyze", json=payload)
    print(json.dumps(res.json(), indent=2, ensure_ascii=False))
except Exception as e:
    print(f"Error: {e}")
