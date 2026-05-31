#include <WiFi.h>
#include <PubSubClient.h>

// ================================
// WIFI
// ================================
const char* WIFI_SSID = "Wokwi-GUEST";
const char* WIFI_PASS = "";

// ================================
// MQTT
// Broker anonimo: sem usuario e senha
// ================================
const char* MQTT_HOST = "host.wokwi.internal";
const uint16_t MQTT_PORT = 1883;
const char* MQTT_TOPIC = "lixeira/nivel";

// ================================
// PINOS - ESP32 GPIO
// ================================
const int PIN_TRIG = 5;
const int PIN_ECHO = 18;
const int PIN_LED  = 19;

// ================================
// MODELO DA LIXEIRA
// 20 cm = vazia
// 10 cm = 50%
// 4 cm  = 80%
// ================================
const float BIN_HEIGHT_CM = 20.0f;

// ================================
// OBJETOS
// ================================
WiFiClient wifiClient;
PubSubClient mqttClient(wifiClient);

// ================================
// CONTROLE
// ================================
unsigned long lastPublishAt = 0;
unsigned long lastReconnectAt = 0;
unsigned long lastBlinkAt = 0;
bool ledBlinkState = false;

// ================================
// WIFI
// ================================
void connectWiFi() {
  if (WiFi.status() == WL_CONNECTED) return;

  Serial.println("Conectando no WiFi...");
  WiFi.begin(WIFI_SSID, WIFI_PASS);

  int tentativas = 0;
  while (WiFi.status() != WL_CONNECTED && tentativas < 40) {
    delay(250);
    Serial.print(".");
    tentativas++;
  }
  Serial.println();

  if (WiFi.status() == WL_CONNECTED) {
    Serial.println("WiFi conectado.");
    Serial.print("IP local: ");
    Serial.println(WiFi.localIP());
  } else {
    Serial.println("Falha ao conectar no WiFi.");
  }
}

// ================================
// TESTE TCP MQTT
// ================================
bool testTcpConnection() {
  WiFiClient testClient;
  testClient.setTimeout(5000);

  Serial.print("Testando TCP MQTT em ");
  Serial.print(MQTT_HOST);
  Serial.print(":");
  Serial.print(MQTT_PORT);
  Serial.print(" ... ");

  bool ok = testClient.connect(MQTT_HOST, MQTT_PORT);
  testClient.stop();

  Serial.println(ok ? "OK" : "FALHOU");
  return ok;
}

// ================================
// MQTT
// ================================
void connectMQTT() {
  if (WiFi.status() != WL_CONNECTED) {
    Serial.println("MQTT abortado: sem WiFi.");
    return;
  }

  if (!testTcpConnection()) {
    Serial.println("Broker inacessivel via TCP.");
    return;
  }

  String clientId = "smartbin-";
  clientId += String((uint32_t)ESP.getEfuseMac(), HEX);

  Serial.print("Conectando no MQTT com clientId: ");
  Serial.println(clientId);

  bool ok = mqttClient.connect(clientId.c_str());

  if (ok) {
    Serial.println("MQTT conectado.");
  } else {
    Serial.print("Falha no MQTT. state() = ");
    Serial.println(mqttClient.state());
  }
}

// ================================
// SENSOR
// ================================
float measureDistanceCm() {
  digitalWrite(PIN_TRIG, LOW);
  delayMicroseconds(2);

  digitalWrite(PIN_TRIG, HIGH);
  delayMicroseconds(10);
  digitalWrite(PIN_TRIG, LOW);

  long duration = pulseIn(PIN_ECHO, HIGH, 30000UL);

  if (duration == 0) {
    return -1.0f;
  }

  return duration / 58.0f;
}

// ================================
// NIVEL
// ================================
int fillPercent(float distanceCm) {
  float fill = (BIN_HEIGHT_CM - distanceCm) / BIN_HEIGHT_CM * 100.0f;

  if (fill < 0.0f) fill = 0.0f;
  if (fill > 100.0f) fill = 100.0f;

  return (int)(fill + 0.5f);
}

const char* classifyStatus(int fill) {
  if (fill < 50) return "normal";
  if (fill < 80) return "alerta";
  return "critico";
}

// ================================
// LED
// normal  -> OFF
// alerta  -> piscando
// critico -> ON
// ================================
void updateLed(int fill, unsigned long now) {
  if (fill < 50) {
    digitalWrite(PIN_LED, LOW);
    ledBlinkState = false;
    return;
  }

  if (fill < 80) {
    if (now - lastBlinkAt >= 500) {
      lastBlinkAt = now;
      ledBlinkState = !ledBlinkState;
      digitalWrite(PIN_LED, ledBlinkState ? HIGH : LOW);
    }
    return;
  }

  digitalWrite(PIN_LED, HIGH);
}

void setup() {
  Serial.begin(115200);
  delay(500);

  pinMode(PIN_TRIG, OUTPUT);
  pinMode(PIN_ECHO, INPUT);
  pinMode(PIN_LED, OUTPUT);

  digitalWrite(PIN_TRIG, LOW);
  digitalWrite(PIN_LED, LOW);

  Serial.println("=== SMART BIN - WIFI + MQTT ===");

  mqttClient.setServer(MQTT_HOST, MQTT_PORT);
  mqttClient.setKeepAlive(30);

  connectWiFi();
  connectMQTT();
}

void loop() {
  unsigned long now = millis();

  if (WiFi.status() != WL_CONNECTED) {
    connectWiFi();
    delay(250);
    return;
  }

  if (!mqttClient.connected()) {
    if (now - lastReconnectAt >= 5000) {
      lastReconnectAt = now;
      connectMQTT();
    }
  }

  mqttClient.loop();

  float distance = measureDistanceCm();

  if (distance < 0) {
    Serial.println("Falha na leitura do HC-SR04");
    digitalWrite(PIN_LED, LOW);
    delay(500);
    return;
  }

  int fill = fillPercent(distance);
  const char* status = classifyStatus(fill);

  updateLed(fill, now);

  if (now - lastPublishAt >= 5000) {
    lastPublishAt = now;

    char payload[200];

    snprintf(
      payload,
      sizeof(payload),
      "{\"binId\":\"bin07\",\"distanceCm\":%.1f,\"fillLevelPercent\":%d,\"status\":\"%s\",\"ts\":%lu}",
      distance,
      fill,
      status,
      now
    );

    bool publishOk = false;
    if (mqttClient.connected()) {
      publishOk = mqttClient.publish(MQTT_TOPIC, payload);
    }

    Serial.print("Distancia: ");
    Serial.print(distance, 1);
    Serial.print(" cm | Nivel: ");
    Serial.print(fill);
    Serial.print("% | Status: ");
    Serial.println(status);

    Serial.print("Payload: ");
    Serial.println(payload);

    Serial.print("Publish MQTT: ");
    Serial.println(publishOk ? "OK" : "FALHOU");
    Serial.println("----------------------------");
  }

  delay(100);
}