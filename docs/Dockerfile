FROM python:3.12-slim
WORKDIR /app

COPY requirements-docs.txt /app/
RUN pip install --no-cache-dir -r requirements-docs.txt

COPY mkdocs.yml /app/
COPY docs/ /app/docs/

EXPOSE 8000
CMD ["mkdocs", "serve", "-a", "0.0.0.0:8000"]
