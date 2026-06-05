# ECommerceShop (EComm)

Интернет-магазин на **.NET 10**, **PostgreSQL**, витрина на **React**, без платежей.

## Состав

| Компонент | Технология | URL (локально) |
|-----------|------------|----------------|
| **client/** | React + Vite + TypeScript | http://localhost:5173 |
| `ECommerceShop.Api` | ASP.NET Core Web API + JWT | http://localhost:5182 |
| `ECommerceShop.Admin` | Blazor Server (админка) | http://localhost:5181 |

> Проект `ECommerceShop.Web` (Razor Pages) устарел и убран из solution — витрина только в `client/`.

## Быстрый старт

### 1. PostgreSQL

```powershell
cd C:\Users\admin\dev\EComm
docker compose up -d
```

### 2. API

```powershell
dotnet run --project src/ECommerceShop.Api
```

### 3. Витрина (React)

```powershell
cd client
npm install
npm run dev
```

Vite проксирует `/api` и `/uploads` на `http://localhost:5182`.

### 4. Админка (опционально)

```powershell
dotnet run --project src/ECommerceShop.Admin
```

## Учётные данные

**Админка** (seed): `admin@local.shop` / `Admin123!`

**Покупатель**: регистрация на http://localhost:5173/register

## Сборка

```powershell
dotnet build
cd client && npm run build
```

## Архитектура

- **Backend**: модульный монолит (Domain → Application → Infrastructure)
- **Витрина**: SPA, JWT в `localStorage`, `cartId` в `localStorage`
- **Админка**: cookie + Identity (отдельное приложение)

## Дальше

- Платежи, email, деплой API + статика React
