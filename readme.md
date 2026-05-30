# SmartBin

Sistema IoT de monitoramento de lixeiras inteligentes. Um ESP32 (simulado no Wokwi) mede o nível de preenchimento de uma lixeira com sensor ultrassônico, publica os dados via MQTT e uma API ASP.NET Core persiste as leituras em MySQL, disponibilizando dashboard e endpoints REST.

---

## Arquitetura

```
ESP32 / Wokwi Simulator
        │
        │  WiFi + MQTT (TCP 1883)
        ▼
  MQTT Broker (Mosquitto)
        │
        │  Assinatura do tópico: lixeira/nivel
        ▼
 SmartBin.Web (ASP.NET Core)
  ├── MqttSubscriberHostedService
  ├── BinMeasurementIngestionService
  ├── BinStatusCalculator
  └── Entity Framework Core
        │
        ▼
    MySQL (smartbin)
        │
        ▼
  REST API + Dashboard (Razor Pages)
```

---

## Projetos

| Projeto | Tecnologia | Descrição |
|---------|-----------|-----------|
| `SmartBin.Web` | ASP.NET Core 8 | API REST, ingestão MQTT, dashboard |
| `SmartBin.Wowki` | Arduino C++ / PlatformIO | Firmware ESP32 com sensor HC-SR04 |

---

## Stack

**Backend**
- .NET 8 / ASP.NET Core
- MQTTnet 5.1
- Entity Framework Core 9
- Pomelo.EntityFrameworkCore.MySql 9
- Swagger / Swashbuckle

**Firmware IoT**
- ESP32-DevKit-C v4
- Arduino Framework (PlatformIO)
- PubSubClient 2.8 (MQTT)
- Wokwi Simulator

**Infraestrutura**
- MySQL 8
- Broker MQTT (Mosquitto recomendado)

---

## Funcionalidades

### SmartBin.Web

- **Ingestão MQTT**: serviço em background (`IHostedService`) que se conecta ao broker, assina o tópico configurado e persiste cada leitura automaticamente.
- **Cálculo de status**: classifica cada lixeira em três estados com base no percentual de preenchimento.
- **API REST**: endpoints para gerenciar lixeiras e consultar histórico de medições.
- **Dashboard**: página Razor com resumo em tempo real das lixeiras e seus status.
- **Migrations automáticas**: o banco é criado/atualizado na inicialização da aplicação.

### SmartBin.Wowki

- Leitura do sensor ultrassônico HC-SR04 (pinos TRIG: GPIO 5, ECHO: GPIO 18).
- Cálculo do percentual de preenchimento com base na altura configurada da lixeira (padrão: 20 cm).
- LED de status (GPIO 19): apagado em nível normal, piscando em alerta, aceso em crítico.
- Publicação MQTT em JSON a cada 5 segundos.

---

## Regras de Status

| Percentual | Status | LED |
|-----------|--------|-----|
| < 50% | `normal` | Apagado |
| 50% – 79% | `alerta` | Piscando (500 ms) |
| ≥ 80% | `critico` | Aceso |

---

## Payload MQTT

**Tópico:** `lixeira/nivel`

```json
{
  "binId": "BIN-001",
  "distanceCm": 12.5,
  "fillLevelPercent": 75,
  "timestamp": "2026-04-27T18:30:00Z"
}
```

> O firmware Wokwi usa os campos `deviceId`, `fillPercent`, `status` e `ts`. Certifique-se de alinhar o payload com o que `BinMeasurementIngestionService` espera ou ajuste o mapeamento.

---

## Configuração

### 1. Banco de dados MySQL

Execute o script em `database/init.sql` ou rode manualmente:

```sql
CREATE DATABASE IF NOT EXISTS smartbin
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

CREATE USER IF NOT EXISTS 'smartbin_app'@'localhost' IDENTIFIED BY 'TROQUE_A_SENHA';
GRANT ALL PRIVILEGES ON smartbin.* TO 'smartbin_app'@'localhost';
FLUSH PRIVILEGES;
```

### 2. appsettings.json

`src/SmartBin.Web/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "server=localhost;port=3306;database=smartbin;user=smartbin_app;password=TROQUE_A_SENHA;TreatTinyAsBoolean=true;"
  },
  "Mqtt": {
    "Host": "localhost",
    "Port": 1883,
    "Topic": "lixeira/nivel",
    "ClientId": "smartbin-web-subscriber",
    "Username": "",
    "Password": "",
    "UseTls": false,
    "ReconnectDelaySeconds": 5
  }
}
```

### 3. Variáveis de ambiente (opcional)

Prefixo `SMARTBIN_` sobrescreve qualquer valor do appsettings:

```powershell
$env:SMARTBIN_ConnectionStrings__DefaultConnection = "server=localhost;port=3306;database=smartbin;user=smartbin_app;password=SUA_SENHA;TreatTinyAsBoolean=true;"
$env:SMARTBIN_Mqtt__Host = "localhost"
$env:SMARTBIN_Mqtt__Port = "1883"
$env:SMARTBIN_Mqtt__Topic = "lixeira/nivel"
```

### 4. Firmware Wokwi

Em `src/SmartBin.Wowki/sketch.ino`, configure:

```cpp
const char* MQTT_HOST = "host.wokwi.internal";
```

---

## Como executar

### Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- MySQL 8 rodando localmente ou via Docker
- Broker MQTT (ex: `docker run -p 1883:1883 eclipse-mosquitto`)
- [PlatformIO](https://platformio.org/) + extensão Wokwi no VS Code (para o firmware)

### API (SmartBin.Web)

```bash
cd src/SmartBin.Web
dotnet restore
dotnet run
```

A aplicação aplica migrations automaticamente e fica disponível em:

```
http://localhost:5000/dashboard
http://localhost:5000/swagger
```

### Firmware (SmartBin.Wowki)

1. Abra a pasta `src/SmartBin.Wowki` no VS Code com a extensão Wokwi instalada.
2. Configure `MQTT_HOST` no `sketch.ino` com o IP do seu broker.
3. Inicie a simulação pelo Wokwi (`diagram.json`).

---

## Endpoints da API

| Método | Rota | Descrição |
|--------|------|-----------|
| `GET` | `/api/health` | Health check |
| `GET` | `/api/bins` | Lista todas as lixeiras |
| `POST` | `/api/bins` | Cadastra nova lixeira |
| `GET` | `/api/bins/{externalId}` | Detalhes de uma lixeira |
| `GET` | `/api/bins/{externalId}/current-status` | Status atual |
| `GET` | `/api/bins/{externalId}/measurements?take=100` | Histórico de medições |
| `GET` | `/api/dashboard/summary` | Resumo para o dashboard |
| `GET` | `/dashboard` | Interface web do dashboard |
| `GET` | `/swagger` | Documentação interativa da API |

---

## Testar publicação MQTT manualmente

```bash
mosquitto_pub -h localhost -p 1883 -t lixeira/nivel \
  -m '{"binId":"BIN-001","distanceCm":12.5,"fillLevelPercent":75,"timestamp":"2026-04-27T18:30:00Z"}'
```

---

## Estrutura de pastas

```
SmartBin/
├── database/
│   └── init.sql               # Script de criação do banco
├── src/
│   ├── SmartBin.Web/          # API ASP.NET Core
│   │   ├── Controllers/       # BinsController, DashboardController, HealthController
│   │   ├── Data/              # SmartBinDbContext (EF Core)
│   │   ├── Domain/            # Entidades: SmartBin, BinMeasurement, BinStatus
│   │   ├── Dtos/              # Objetos de transferência de dados
│   │   ├── Migrations/        # Migrations do EF Core
│   │   ├── Mqtt/              # MqttSubscriberHostedService
│   │   ├── Options/           # MqttOptions
│   │   ├── Pages/             # Dashboard.cshtml (Razor)
│   │   ├── Services/          # BinMeasurementIngestionService, BinStatusCalculator
│   │   └── Program.cs         # Ponto de entrada e configuração DI
│   └── SmartBin.Wowki/        # Firmware ESP32
│       ├── sketch.ino         # Lógica principal do firmware
│       ├── diagram.json       # Circuito Wokwi
│       ├── platformio.ini     # Configuração PlatformIO
│       └── wokwi.toml         # Configuração do simulador
└── SmartBin.sln               # Solução Visual Studio
```
