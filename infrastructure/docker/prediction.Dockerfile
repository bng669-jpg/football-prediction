FROM python:3.12-slim AS runtime
WORKDIR /app

COPY src/prediction-engine/requirements.txt ./
RUN pip install --no-cache-dir -r requirements.txt

COPY src/prediction-engine/ .

EXPOSE 8000
CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8000"]
