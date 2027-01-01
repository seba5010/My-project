# Etapa 1: compilar el módulo Rust salas_rs con maturin
FROM rust:1-slim-bookworm AS builder

RUN apt-get update \
    && apt-get install -y --no-install-recommends python3 python3-venv python3-dev \
    && rm -rf /var/lib/apt/lists/*

RUN python3 -m venv /opt/build-venv \
    && /opt/build-venv/bin/pip install --no-cache-dir "maturin>=1.7,<2"

WORKDIR /build/salas_rs
COPY salas_rs/Cargo.toml salas_rs/Cargo.lock salas_rs/pyproject.toml ./
COPY salas_rs/src ./src

RUN /opt/build-venv/bin/maturin build --release --out /wheels

# Etapa 2: imagen final con Daphne en un solo proceso y usuario sin privilegios
FROM python:3.12-slim-bookworm

ENV PYTHONDONTWRITEBYTECODE=1 \
    PYTHONUNBUFFERED=1 \
    DEBUG=False

WORKDIR /app

COPY requirements.txt ./
COPY --from=builder /wheels /wheels
RUN pip install --no-cache-dir -r requirements.txt /wheels/*.whl \
    && rm -rf /wheels

COPY . .

RUN useradd --create-home --shell /usr/sbin/nologin app \
    && mkdir -p /app/media \
    && chown -R app:app /app

USER app

EXPOSE 8000

# Un solo proceso: las salas y conexiones viven en la memoria de este proceso.
CMD ["daphne", "-b", "0.0.0.0", "-p", "8000", "villa_chef_api.asgi:application"]
