const int vibrationPin = 8;
const unsigned long cooldownMilliseconds = 50;

int lastReading = HIGH;
unsigned long lastVibrationTime = 0;


void setup()
{
  pinMode(vibrationPin, INPUT_PULLUP);
  Serial.begin(9600);
}


void loop()
{
  int reading = digitalRead(vibrationPin);

  // 震动开关的 LOW 脉冲可能非常短，因此在下降沿立即发送。
  // 冷却时间只用于合并同一次震动产生的连续抖动。
  if (
    lastReading == HIGH &&
    reading == LOW &&
    millis() - lastVibrationTime >= cooldownMilliseconds
  )
  {
    Serial.println("VIBRATION");
    lastVibrationTime = millis();
  }

  lastReading = reading;

  delay(1);
}
