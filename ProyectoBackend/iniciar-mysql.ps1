# --- Script Maestro: Docker Compose completo (MySQL + API) ---

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "  Levantando entorno completo con Docker Compose..." -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan

# Levanta ambos contenedores (MySQL y la API) esperando automáticamente a que MySQL esté healthy
docker-compose up --build -d

Write-Host "==================================================" -ForegroundColor Green
Write-Host "  Todo en marcha!" -ForegroundColor Green
Write-Host "  - API disponible en: http://localhost:5000" -ForegroundColor Green
Write-Host "  - MySQL disponible en el puerto: 3307" -ForegroundColor Green
Write-Host "==================================================" -ForegroundColor Cyan