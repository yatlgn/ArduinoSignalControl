float periodMsB[5];
float pulseWidthMsB[5];
int dacValuesB[5];

struct Pulse {
  float amplitude;
  float frequency;
  float dutyPct;
  float leadlagPct;   
  float angle;
};

// 5 pulse
Pulse pulses[5] = {
  {2.3, 20.0, 40.0, 0.0, 0.0},
  {2.0, 20.0, 40.0, 0.0, 0.0},
  {2.0, 20.0, 40.0, 0.0, 0.0},
  {2.0, 20.0, 40.0, 0.0, 0.0},
  {2.0, 20.0, 40.0, 0.0, 0.0}
};

int activePulseCount = 4; // Başlangıçta 4 pulse

enum isInvert { INVERT_ON, INVERT_OFF };
isInvert currentInvert = INVERT_OFF;

enum Mode { MODE_PULSE, MODE_SINE };
Mode currentMode = MODE_PULSE;

float sineFreq = 20.0;
float sineAmp = 2.0;

// Pulse hesaplama
void computeB() {
  for (int i = 0; i < activePulseCount; i++) {
    pulses[i].amplitude = constrain(pulses[i].amplitude, 0.0, 2.77);
    pulses[i].dutyPct   = constrain(pulses[i].dutyPct, 0.0, 100.0);
    pulses[i].frequency = max(pulses[i].frequency, 0.01);

    periodMsB[i]     = 1000.0 / pulses[i].frequency;
    pulseWidthMsB[i] = (pulses[i].dutyPct / 100.0) * periodMsB[i];

    if (pulseWidthMsB[i] > periodMsB[i]) pulseWidthMsB[i] = periodMsB[i];

    dacValuesB[i] = (int)((pulses[i].amplitude / 2.77) * 4095.0);
  }
}

// Pulse parse etme
void parsePulses(String line) {
  line.trim();
  int pulseIndex = 0;

  while (pulseIndex < activePulseCount) {
    int sepIndex = line.indexOf(';');
    String part = (sepIndex == -1) ? line : line.substring(0, sepIndex);
    line = (sepIndex == -1) ? "" : line.substring(sepIndex + 1);

    int c1 = part.indexOf(',');
    int c2 = part.indexOf(',', c1 + 1);
    int c3 = part.indexOf(',', c2 + 1);
    int c4 = part.indexOf(',', c3 + 1);

    if (c1 == -1 || c2 == -1 || c3 == -1 || c4 == -1) return;

    float a   = part.substring(0, c1).toFloat();
    float f   = part.substring(c1 + 1, c2).toFloat();
    float d   = part.substring(c2 + 1, c3).toFloat();
    float lag = part.substring(c3 + 1, c4).toFloat();
    float ang = part.substring(c4 + 1).toFloat();

    if (lag < -0.5) lag = -0.5;
    else if (lag > 0.5) lag = 0.5;

    pulses[pulseIndex].amplitude  = a;
    pulses[pulseIndex].frequency  = f;
    pulses[pulseIndex].dutyPct    = d;
    pulses[pulseIndex].leadlagPct = lag;
    pulses[pulseIndex].angle      = ang;

    pulseIndex++;
    if (line.length() == 0) break;
  }

  computeB();
}

// Sinüs parse
void parseSinus(String line) {
  int commaIndex = line.indexOf(',');
  if (commaIndex == -1) return;

  float f = line.substring(0, commaIndex).toFloat();
  float a = line.substring(commaIndex + 1).toFloat();

  if (f <= 0.0) f = 1.0;
  if (a < 0.0) a = 0.0;
  if (a > 2.77) a = 2.77;

  sineFreq = f;
  sineAmp = a;
}

// Mod ayarlama
void setModePulseCount(int mode) {
  switch(mode) {
    case 1: activePulseCount = 2; break; // Mode 1: 2 pulse
    case 2: activePulseCount = 4; break; // Mode 2: 4 pulse
    case 3: activePulseCount = 5; break; // Mode 3: 5 pulse
    default: activePulseCount = 4;
  }
  computeB();
}

void setup() {
  analogWriteResolution(12);
  Serial.begin(9600);
  pinMode(DAC1, OUTPUT);
  computeB();
}

void loop() {
  static String inputLine = "";

  while (Serial.available()) {
    char c = Serial.read();
    if (c == '<') {
      inputLine = "";
    } else if (c == '>') {
      inputLine.trim();

      // Invert komutları
      if (inputLine == "Invert:ON") {
        currentInvert = INVERT_ON;
        inputLine = "";
        continue;
      } else if (inputLine == "Invert:OFF") {
        currentInvert = INVERT_OFF;
        inputLine = "";
        continue;
      }

      // Mod seçimi
      if (inputLine.startsWith("Mode:")) {
        int m = inputLine.substring(5).toInt();
        setModePulseCount(m);
        inputLine = "";
        continue;
      }

      // Pulse veya sinüs modu seçimi
      if (inputLine == "@B") {
        currentMode = MODE_SINE;
        inputLine = "";
        continue;
      } else if (inputLine == "@A") {
        currentMode = MODE_PULSE;
        inputLine = "";
        continue;
      }

      if (currentMode == MODE_SINE) {
        parseSinus(inputLine);
      } else {
        parsePulses(inputLine);
      }

      inputLine = "";
    } else {
      inputLine += c;
    }
  }

  if (currentMode == MODE_SINE) {
    int steps = 100;
    float intervalUs = 1e6 / (sineFreq * steps);

    for (int i = 0; i < steps; i++) {
      float angle = 2 * PI * i / steps;
      float value = (sin(angle) + 1.0) / 2.0;
      float volt = value * sineAmp;

      if (currentInvert == INVERT_ON) {
        volt = 2.77 - volt;
        if (volt < 0.0) volt = 0.0;
      }

      int dacVal = (int)((volt / 2.77) * 4095.0);
      analogWrite(DAC1, dacVal);
      delayMicroseconds((unsigned long)intervalUs);
    }

    return; // Pulse kısmını çalıştırma
  }

  // Pulse Train hesaplamaları
  unsigned long periodUs[5];
  unsigned long highTimeUs[5];
  unsigned long lowTimeUs[5];

  for (int i = 0; i < activePulseCount; i++) {
    periodUs[i]    = (unsigned long)(periodMsB[i] * 1000.0 + 0.5);
    highTimeUs[i]  = (unsigned long)(pulseWidthMsB[i] * 1000.0 + 0.5);
    lowTimeUs[i]   = periodUs[i] - highTimeUs[i];
  }

  for (int i = activePulseCount - 1; i >= 0; i--) {
    long shiftUs = (long)(-pulses[i].leadlagPct * periodMsB[i] * 1000.0);

    int prev = (i == 0) ? activePulseCount - 1 : i - 1;
    lowTimeUs[i] += shiftUs;
    lowTimeUs[prev] -= shiftUs;

    if ((long)lowTimeUs[i] < 0) lowTimeUs[i] = 0;
    if ((long)lowTimeUs[prev] < 0) lowTimeUs[prev] = 0;
  }

  for (int i = 0; i < activePulseCount; i++) {
    int steps = 50;
    float angleFactor = pulses[i].angle / 100.0;
    float totalIncrease = pulses[i].amplitude * angleFactor;
    float increasePerStep = totalIncrease / steps;
    float baseAmp = pulses[i].amplitude;
    int delayPerStep = highTimeUs[i] / steps;

    for (int j = 0; j < steps; j++) {
      float currentAmp = baseAmp + (j * increasePerStep);
      if (currentAmp > 2.77) currentAmp = 2.77;

      if (currentInvert == INVERT_ON) {
        currentAmp = 2.77 - currentAmp;
        if (currentAmp < 0.0) currentAmp = 0.0;
      }

      int dacVal = (int)((currentAmp / 2.77) * 4095.0);
      analogWrite(DAC1, dacVal);
      delayMicroseconds(delayPerStep);
    }

    if (currentInvert == INVERT_ON) analogWrite(DAC1, 4095);
    else analogWrite(DAC1, 0);

    delayMicroseconds(lowTimeUs[i]);
  }
}
