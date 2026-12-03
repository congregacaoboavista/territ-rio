<#
.SYNOPSIS
    Gera a pasta pronta para enviar ao servidor (SmarterASP.NET / IIS).

.DESCRIPTION
    1. Compila o front (React + Vite) em frontend/dist.
    2. Copia o front compilado para backend/src/Territorios.Api/wwwroot.
    3. Publica a API .NET em modo Release na pasta backend/publicado/site.
    4. Confere que nenhum segredo entrou no pacote.

    O conteúdo de backend/publicado/site é o que vai para a raiz do site no servidor.
    Passo a passo completo em backend\docs\DEPLOY_SMARTERASP.md.

.PARAMETER Autocontido
    Leva o runtime do .NET junto no pacote (pasta maior). Use só se o servidor
    não tiver o .NET 10 instalado.

.PARAMETER Runtime
    Plataforma do pacote autocontido. Padrão: win-x64. Use win-x86 se o pool
    do IIS estiver em 32 bits.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File backend\publicar.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File backend\publicar.ps1 -Autocontido
#>
[CmdletBinding()]
param(
    [switch]$Autocontido,
    [ValidateSet('win-x64', 'win-x86')]
    [string]$Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'

$raiz = Split-Path -Parent $PSScriptRoot
$frontend = Join-Path $raiz 'frontend'
$projetoApi = Join-Path $raiz 'backend\src\Territorios.Api\Territorios.Api.csproj'
$wwwroot = Join-Path $raiz 'backend\src\Territorios.Api\wwwroot'
$saida = Join-Path $raiz 'backend\publicado\site'

function Invoke-Etapa {
    param([string]$Titulo, [scriptblock]$Comando)
    Write-Host ''
    Write-Host "==> $Titulo" -ForegroundColor Cyan
    & $Comando
    if ($LASTEXITCODE -ne 0) {
        throw "Falhou: $Titulo (código $LASTEXITCODE)."
    }
}

foreach ($ferramenta in 'node', 'npm', 'dotnet') {
    if (-not (Get-Command $ferramenta -ErrorAction SilentlyContinue)) {
        throw "Não encontrei '$ferramenta' no PATH. Instale o Node.js 22.22+ e o .NET SDK 10."
    }
}

# ---------------------------------------------------------------- 1. Front
Push-Location $frontend
try {
    Invoke-Etapa 'Instalando as dependências do front (npm ci)' { npm ci --no-audit --no-fund }
    Invoke-Etapa 'Compilando o front (vite build)' { npm run build }
}
finally {
    Pop-Location
}

# ---------------------------------------------------------------- 2. wwwroot
Write-Host ''
Write-Host '==> Copiando o front compilado para a API (wwwroot)' -ForegroundColor Cyan
if (Test-Path $wwwroot) {
    Remove-Item $wwwroot -Recurse -Force
}
Copy-Item (Join-Path $frontend 'dist') $wwwroot -Recurse

# ---------------------------------------------------------------- 3. API
if (Test-Path $saida) {
    Remove-Item $saida -Recurse -Force
}

$argumentos = @('publish', $projetoApi, '-c', 'Release', '-o', $saida, '--nologo')
if ($Autocontido) {
    $argumentos += @('-r', $Runtime, '--self-contained', 'true')
}
Invoke-Etapa 'Publicando a API (dotnet publish)' { dotnet @argumentos }

# ---------------------------------------------------------------- 4. Conferência
Write-Host ''
Write-Host '==> Conferindo o pacote' -ForegroundColor Cyan

$obrigatorios = 'Territorios.Api.dll', 'web.config', 'appsettings.json', 'wwwroot\index.html'
foreach ($arquivo in $obrigatorios) {
    if (-not (Test-Path (Join-Path $saida $arquivo))) {
        throw "O pacote está incompleto: falta $arquivo."
    }
}

# Segredos nunca vão no pacote: a connection string e as chaves ficam no servidor.
$proibidos = @(Get-ChildItem $saida -Recurse -Force | Where-Object {
        $_.Name -like 'appsettings.Production*.json' -or
        $_.Name -like '.env*' -or
        $_.Name -like '*.backup*' -or
        $_.FullName -match '\\App_Data(\\|$)'
    })
if ($proibidos.Count -gt 0) {
    $proibidos | ForEach-Object { Write-Host "  $($_.FullName)" -ForegroundColor Red }
    throw 'O pacote contém arquivos que não podem ir para o servidor. Nada foi enviado; apague-os e rode de novo.'
}

$tamanho = (Get-ChildItem $saida -Recurse -File | Measure-Object Length -Sum).Sum / 1MB
Write-Host ''
Write-Host ('Pacote pronto: {0} ({1:N1} MB)' -f $saida, $tamanho) -ForegroundColor Green
Write-Host ''
Write-Host 'Próximos passos (detalhes em backend\docs\DEPLOY_SMARTERASP.md):'
Write-Host '  1. Envie o CONTEÚDO de backend\publicado\site para a raiz do site (FTP ou Web Deploy).'
Write-Host '  2. No servidor, crie o appsettings.Production.json com a connection string.'
Write-Host '  3. Abra /health no navegador: deve responder "Healthy".'
