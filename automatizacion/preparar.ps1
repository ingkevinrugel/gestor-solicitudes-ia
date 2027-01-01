# Instala o actualiza los flujos de n8n y lo arranca. Se puede repetir las veces que haga falta.
# Los flujos de la carpeta «flujos» sustituyen a los que haya en n8n con el mismo identificador.
$ErrorActionPreference = 'Stop'
$OutputEncoding = New-Object System.Text.UTF8Encoding $false
Set-Location $PSScriptRoot

function Assert-Exito($paso) {
    if ($LASTEXITCODE -ne 0) { throw "Ha fallado: $paso" }
}

function Wait-N8n {
    Write-Host 'Esperando a n8n...'
    $limite = (Get-Date).AddMinutes(3)
    while ((Get-Date) -lt $limite) {
        Start-Sleep -Seconds 2
        try { if ((Invoke-WebRequest -UseBasicParsing http://localhost:5678/healthz/readiness -TimeoutSec 3).StatusCode -eq 200) { return } } catch { }
    }
    throw 'n8n no responde. Mira «docker compose logs n8n».'
}

docker info --format '{{.ServerVersion}}' | Out-Null
Assert-Exito 'conectar con Docker. Abre Docker Desktop y espera a que arranque'

# La clave cifra las credenciales guardadas en n8n. Si se pierde, hay que volver a crearlas.
if (-not (Test-Path .env)) {
    $bytes = New-Object byte[] 32
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    $clave = -join ($bytes | ForEach-Object { $_.ToString('x2') })
    [IO.File]::WriteAllText("$PSScriptRoot\.env", "N8N_ENCRYPTION_KEY=$clave`n")
}

$linea = dotnet user-secrets list -p ..\backend\src\GestorSolicitudes.Api | Where-Object { $_ -like 'Seguridad:Clave = *' }
if (-not $linea) { throw 'Falta «Seguridad:Clave» en user-secrets. Consulta el README.' }
$claveApi = $linea.Substring('Seguridad:Clave = '.Length)

$credenciales = ConvertTo-Json -Depth 5 -InputObject @(
    @{
        id = 'gestorApi'; name = 'API del gestor'; type = 'httpHeaderAuth'
        # La clave solo se puede enviar a la API.
        data = @{ name = 'X-Api-Key'; value = $claveApi; allowedHttpRequestDomains = 'domains'; allowedDomains = 'host.docker.internal' }
    },
    @{
        id = 'gestorCorreo'; name = 'Correo'; type = 'smtp'
        data = @{ host = 'correo'; port = 1025; secure = $false; disableStartTls = $true; user = ''; password = '' }
    }
)

# n8n crea sus claves internas en el primer arranque; sin ellas no admite credenciales.
docker compose up -d
Assert-Exito 'arrancar n8n'
Wait-N8n

# Las credenciales entran por la entrada estándar y el archivo del contenedor se borra al terminar.
# PowerShell puede añadir una marca invisible al principio, según la consola: «sed» la quita.
$credenciales | docker compose exec -T -e N8N_LOG_LEVEL=warn n8n sh -c 'umask 077; sed ''1s/^[^[]*//'' > /tmp/c.json && n8n import:credentials --input=/tmp/c.json; r=$?; rm -f /tmp/c.json; exit $r'
Assert-Exito 'guardar las credenciales'

docker compose exec -T -e N8N_LOG_LEVEL=warn n8n n8n import:workflow --separate --input=/flujos
Assert-Exito 'instalar los flujos'
foreach ($archivo in Get-ChildItem flujos\*.json) {
    $flujo = Get-Content $archivo.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
    docker compose exec -T -e N8N_LOG_LEVEL=warn n8n n8n publish:workflow --id=$($flujo.id)
    Assert-Exito "publicar $($archivo.Name)"
}

# Los flujos publicados empiezan a funcionar al reiniciar.
docker compose restart n8n
Assert-Exito 'reiniciar n8n'
Wait-N8n

Write-Host ''
Write-Host 'Listo.'
Write-Host '  Formulario:       http://localhost:5678/form/solicitud'
Write-Host '  Buzon de prueba:  http://localhost:8025'
Write-Host '  n8n:              http://localhost:5678  (admin@distribuidora.test / admin)'
