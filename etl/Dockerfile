# syntax=docker/dockerfile:1

# Batch ETL job. Runs on demand (compose "tools" profile), sharing the /data volume with the API so
# it can read taskflow.db and write analytics.db.
FROM python:3.14-slim

WORKDIR /app

COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

COPY . .

# Point the scripts at the shared volume so container runs need no path arguments:
#   docker compose --profile tools run --rm etl                 # build analytics (pipeline.py)
#   docker compose --profile tools run --rm etl seed_data.py    # generate demo history
ENV TASKFLOW_SOURCE_DB=/data/taskflow.db \
    TASKFLOW_TARGET_DB=/data/analytics.db

ENTRYPOINT ["python"]
CMD ["pipeline.py"]
