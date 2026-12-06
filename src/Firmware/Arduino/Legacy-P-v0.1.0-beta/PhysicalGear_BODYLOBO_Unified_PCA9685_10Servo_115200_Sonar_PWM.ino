/*
 * Copyright (c) 2026 Studio Hazama 714
 * Licensed under Project Salieri License v1.0
 * SPDX-License-Identifier: LicenseRef-Project-Salieri-1.0
 * See Licenses/Project-Salieri-License-1.0.txt for details.
 */

/*
 * Physical Gear Public
 * Arduino Uno + PCA9685 10-servo bridge + HC-SR04 sonar
 *
 * Commands:
 *   #4 P90    Legacy angle command (0..180 -> 600..2400 us)
 *   #4 U1500  Direct pulse-width command (500..2500 us)
 *
 * Direct U commands are deliberately not calibrated on Arduino. Servo-specific
 * direction, neutral, limits, and angle-to-pulse calibration belong to Unity.
 */

#include <Wire.h>
#include <Adafruit_PWMServoDriver.h>

Adafruit_PWMServoDriver pwm = Adafruit_PWMServoDriver(0x40);

constexpr unsigned long SERIAL_BAUD = 115200;
constexpr uint16_t PWM_FREQUENCY_HZ = 50;

// Legacy P command compatibility only.
constexpr int LEGACY_SERVO_MIN_US = 600;
constexpr int LEGACY_SERVO_MAX_US = 2400;
constexpr int LEGACY_MIN_ANGLE = 0;
constexpr int LEGACY_MAX_ANGLE = 180;

// Common transport acceptance range. This is not a per-servo safe range.
constexpr int DIRECT_MIN_US = 500;
constexpr int DIRECT_MAX_US = 2500;

constexpr uint8_t SONAR_TRIG_PIN = 7;
constexpr uint8_t SONAR_ECHO_PIN = 8;
constexpr unsigned long SONAR_INTERVAL_MS = 100;
constexpr unsigned long SONAR_TIMEOUT_US = 25000;

String inputLine;
unsigned long lastSonarMeasureMs = 0;

uint16_t microsecondsToTicks(int microseconds)
{
    const float periodUs = 1000000.0f / PWM_FREQUENCY_HZ;
    return static_cast<uint16_t>((microseconds * 4096.0f) / periodUs);
}

int servoIdToPcaChannel(int servoId)
{
    switch (servoId)
    {
        case 0: return 8;  // Neck Yaw
        case 1: return 9;  // Neck Pitch
        case 2: return 4;  // Right arm
        case 3: return 5;
        case 4: return 6;
        case 5: return 7;
        case 6: return 0;  // Left arm
        case 7: return 1;
        case 8: return 2;
        case 9: return 3;
        default: return -1;
    }
}

const __FlashStringHelper* servoGroupName(int servoId)
{
    if (servoId == 0 || servoId == 1)
        return F("NECK");
    if (servoId >= 2 && servoId <= 9)
        return F("ARM");
    return F("UNKNOWN");
}

bool tryParseUnsignedInt(String text, int& value)
{
    text.trim();
    if (text.length() == 0)
        return false;

    long parsed = 0;
    for (unsigned int i = 0; i < text.length(); ++i)
    {
        const char c = text.charAt(i);
        if (c < '0' || c > '9')
            return false;

        parsed = parsed * 10L + static_cast<long>(c - '0');
        if (parsed > 32767L)
            return false;
    }

    value = static_cast<int>(parsed);
    return true;
}

bool validateServoId(int servoId, int& channel)
{
    channel = servoIdToPcaChannel(servoId);
    if (channel >= 0)
        return true;

    Serial.print(F("[ERROR] unsupported servoId="));
    Serial.println(servoId);
    return false;
}

void writePulseMicroseconds(int servoId, int pulseUs, bool directCommand)
{
    int channel = -1;
    if (!validateServoId(servoId, channel))
        return;

    if (directCommand &&
        (pulseUs < DIRECT_MIN_US || pulseUs > DIRECT_MAX_US))
    {
        Serial.print(F("[ERROR] pulse out of range servoId="));
        Serial.print(servoId);
        Serial.print(F(" pulseUs="));
        Serial.print(pulseUs);
        Serial.print(F(" accepted="));
        Serial.print(DIRECT_MIN_US);
        Serial.print(F(".."));
        Serial.println(DIRECT_MAX_US);
        return;
    }

    const uint16_t ticks = microsecondsToTicks(pulseUs);
    pwm.setPWM(channel, 0, ticks);

    Serial.print(F("[OK]["));
    Serial.print(directCommand ? F("PWM") : servoGroupName(servoId));
    Serial.print(F("] servoId="));
    Serial.print(servoId);
    Serial.print(F(" ch="));
    Serial.print(channel);
    Serial.print(F(" pulseUs="));
    Serial.print(pulseUs);
    Serial.print(F(" ticks="));
    Serial.println(ticks);
}

void writeLegacyServoAngle(int servoId, int angle)
{
    // Preserve the previous P command behavior, including its 0..180 clamp.
    angle = constrain(angle, LEGACY_MIN_ANGLE, LEGACY_MAX_ANGLE);
    const int pulseUs = map(
        angle,
        LEGACY_MIN_ANGLE,
        LEGACY_MAX_ANGLE,
        LEGACY_SERVO_MIN_US,
        LEGACY_SERVO_MAX_US
    );

    writePulseMicroseconds(servoId, pulseUs, false);
}

void processCommand(String command)
{
    command.trim();
    if (command.length() == 0)
        return;

    if (!command.startsWith("#"))
    {
        Serial.print(F("[ERROR] invalid command: "));
        Serial.println(command);
        return;
    }

    const int pIndex = command.indexOf('P');
    const int uIndex = command.indexOf('U');
    int valueIndex = -1;
    char commandType = '\0';

    if (pIndex >= 0 && (uIndex < 0 || pIndex < uIndex))
    {
        valueIndex = pIndex;
        commandType = 'P';
    }
    else if (uIndex >= 0)
    {
        valueIndex = uIndex;
        commandType = 'U';
    }

    if (valueIndex < 0)
    {
        Serial.print(F("[ERROR] missing P/U: "));
        Serial.println(command);
        return;
    }

    int servoId = -1;
    int value = -1;
    if (!tryParseUnsignedInt(command.substring(1, valueIndex), servoId) ||
        !tryParseUnsignedInt(command.substring(valueIndex + 1), value))
    {
        Serial.print(F("[ERROR] invalid numeric command: "));
        Serial.println(command);
        return;
    }

    if (commandType == 'P')
    {
        writeLegacyServoAngle(servoId, value);
        return;
    }

    writePulseMicroseconds(servoId, value, true);
}

long measureSonarDistanceMm()
{
    digitalWrite(SONAR_TRIG_PIN, LOW);
    delayMicroseconds(2);
    digitalWrite(SONAR_TRIG_PIN, HIGH);
    delayMicroseconds(10);
    digitalWrite(SONAR_TRIG_PIN, LOW);

    const unsigned long echoUs =
        pulseIn(SONAR_ECHO_PIN, HIGH, SONAR_TIMEOUT_US);
    if (echoUs == 0)
        return -1;

    return static_cast<long>(
        (static_cast<unsigned long>(echoUs) * 343UL) / 2000UL
    );
}

void updateSonar()
{
    const unsigned long nowMs = millis();
    if (nowMs - lastSonarMeasureMs < SONAR_INTERVAL_MS)
        return;

    lastSonarMeasureMs = nowMs;
    const long distanceMm = measureSonarDistanceMm();
    if (distanceMm < 0)
    {
        Serial.println(F("[SONAR] invalid"));
        return;
    }

    Serial.print(F("[SONAR] mm="));
    Serial.println(distanceMm);
}

void setup()
{
    Serial.begin(SERIAL_BAUD);
    inputLine.reserve(64);

    Wire.begin();
    pwm.begin();
    pwm.setPWMFreq(PWM_FREQUENCY_HZ);
    delay(10);

    // No servo output until that channel receives its first command.
    for (uint8_t ch = 0; ch <= 9; ++ch)
        pwm.setPWM(ch, 0, 4096);

    pinMode(SONAR_TRIG_PIN, OUTPUT);
    pinMode(SONAR_ECHO_PIN, INPUT);
    digitalWrite(SONAR_TRIG_PIN, LOW);

    Serial.println(F("[READY] Physical Gear PCA9685 bridge + sonar + direct PWM"));
    Serial.println(F("[READY] Commands: #ID Pangle | #ID UpulseUs"));
    Serial.println(F("[READY] Direct PWM accepted=500..2500us"));
    Serial.println(F("[READY] Neck 0..1=>CH8..9 Right 2..5=>CH4..7 Left 6..9=>CH0..3"));
    Serial.print(F("[READY] baud="));
    Serial.println(SERIAL_BAUD);
}

void loop()
{
    while (Serial.available() > 0)
    {
        const char c = static_cast<char>(Serial.read());
        if (c == '\n' || c == '\r')
        {
            if (inputLine.length() > 0)
            {
                processCommand(inputLine);
                inputLine = "";
            }
        }
        else if (inputLine.length() < 63)
        {
            inputLine += c;
        }
    }

    updateSonar();
}
