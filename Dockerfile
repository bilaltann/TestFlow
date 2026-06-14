# Hafif bir Python imajı
FROM python:3.10-slim

# Çalışma dizini
WORKDIR /app

# Test kütüphanesini yükle
RUN pip install pytest pytest-json-report

# Konteyner çalışınca pytest'i JSON formatında rapor üretecek şekilde çalıştır
ENTRYPOINT ["pytest", "test_script.py", "--json-report", "--json-report-file=/app/results.json"]