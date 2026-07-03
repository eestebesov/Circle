# Circle VPS — Link Server

Сервер: `153.75.224.173`  
Домен: **https://circle.junctus.net** → `127.0.0.1:5280`

## DNS

Добавьте A-запись:

| Имя | Тип | Значение |
|-----|-----|----------|
| `circle` | A | `153.75.224.173` |

(зона `junctus.net` → `circle.junctus.net`)

## Первичная настройка VPS

```powershell
$env:VPS_PASSWORD = '***'
python scripts/vps_setup_circle.py
```

Скрипт:

- nginx reverse proxy для `circle.junctus.net`
- systemd `circle-linkserver.service`
- `/opt/circle/deploy-linkserver.sh`
- расширяет certbot-сертификат Junctus на `circle.junctus.net`

## GitHub Secrets (репозиторий Circle)

| Secret | Значение |
|--------|----------|
| `VPS_HOST` | `153.75.224.173` |
| `VPS_USER` | `deploy` |
| `VPS_SSH_KEY` | приватный ключ `/opt/junctus/deploy-keys/github_actions` |

## CI/CD

- `.github/workflows/dotnet-test.yml` — тесты на push/PR
- `.github/workflows/deploy-linkserver.yml` — деплой LinkServer после успешных тестов на `main`
