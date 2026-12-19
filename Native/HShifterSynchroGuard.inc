// ShiftLab adaptation 2026-12-13. Qt and external device transport removed. See PORT.md.
/*
Copyright (C) 2024-2026 Ken Monteith.

This file is part of Bonus FFB.

Bonus FFB is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or any later version.

Bonus FFB is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.

You should have received a copy of the GNU General Public License along with Bonus FFB. If not, see <https://www.gnu.org/licenses/>.
*/

HRESULT HShifterSynchroGuard::start(DeviceConfiguration* devPtr, SlotPattern* spPtr) {
    devices = devPtr;
    slotPattern = spPtr;

    rumbleEff.dwSize = sizeof(DIEFFECT);
    rumbleEff.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    rumbleEff.dwDuration = StallGate::transientUs;
    rumbleEff.dwSamplePeriod = 0;
    rumbleEff.dwGain = DI_FFNOMINALMAX;
    rumbleEff.dwTriggerButton = DIEB_NOTRIGGER;
    rumbleEff.dwTriggerRepeatInterval = 0;
    rumbleEff.cAxes = 1;
    rumbleEff.rgdwAxes = &AXES[1];
    rumbleEff.rglDirection = &FORWARDBACK[0];
    rumbleEff.lpEnvelope = 0;
    rumbleEff.cbTypeSpecificParams = sizeof(DIPERIODIC);
    rumbleEff.lpvTypeSpecificParams = &rumble;
    rumbleEff.dwStartDelay = 0;
    devices->joystick->addEffect("rumble", { GUID_Triangle, &rumbleEff, DIEP_TYPESPECIFICPARAMS });

    rumblePushbackEff.dwSize = sizeof(rumblePushbackEff);
    rumblePushbackEff.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    rumblePushbackEff.dwDuration = StallGate::transientUs;
    rumblePushbackEff.dwSamplePeriod = 0;
    rumblePushbackEff.dwGain = DI_FFNOMINALMAX; 
    rumblePushbackEff.dwTriggerButton = DIEB_NOTRIGGER;
    rumblePushbackEff.dwTriggerRepeatInterval = 0;
    rumblePushbackEff.cAxes = 1;
    rumblePushbackEff.rgdwAxes = &AXES[1];
    rumblePushbackEff.rglDirection = &FORWARDBACK[0];
    rumblePushbackEff.cbTypeSpecificParams = sizeof(DICONSTANTFORCE);
    rumblePushbackEff.lpvTypeSpecificParams = &rumblePushback;
    rumblePushbackEff.dwStartDelay = 0;
    devices->joystick->addEffect("rumblePushback", { GUID_ConstantForce, &rumblePushbackEff });

    engineVibrationEff.dwSize = sizeof(DIEFFECT);
    engineVibrationEff.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    engineVibrationEff.dwDuration = StallGate::transientUs;
    engineVibrationEff.dwSamplePeriod = 0;
    engineVibrationEff.dwGain = DI_FFNOMINALMAX;
    engineVibrationEff.dwTriggerButton = DIEB_NOTRIGGER;
    engineVibrationEff.dwTriggerRepeatInterval = 0;
    engineVibrationEff.cAxes = 1;
    engineVibrationEff.rgdwAxes = &AXES[0];
    engineVibrationEff.rglDirection = &FORWARDBACK[0];
    engineVibrationEff.lpEnvelope = 0;
    engineVibrationEff.cbTypeSpecificParams = sizeof(DIPERIODIC);
    engineVibrationEff.lpvTypeSpecificParams = &engineVibration;
    engineVibrationEff.dwStartDelay = 0;
    devices->joystick->addEffect("engineVibration", { GUID_Triangle, &engineVibrationEff, DIEP_TYPESPECIFICPARAMS | DIEP_NORESTART });

    return DI_OK;
}

void HShifterSynchroGuard::setRumbleRPM() {
    PedalValues pedalValues = devices->getPedalValues();
    JoystickValues joyValues = devices->getJoystickValues();

    double clutchPercent = 1 - (double(pedalValues.clutch) / JOY_MAXPOINT);

    if (grindingState != GrindingState::OFF) {
        double effectScaling = 0;
        JoystickValues joyValues = devices->getJoystickValues();
        double grind_depth_scaled = JOY_MIDPOINT * slotPattern->grind_zone_scale;
        if (grindingState == GrindingState::GRINDING_FWD)
        {

            double grind_point_fwd = JOY_MIDPOINT - grind_depth_scaled;
            effectScaling = scaleRangeValue(joyValues.fb, grind_point_fwd, grind_point_fwd - grindPushbackScalingRange) * -1;
        }
        else
        {

            double grind_point_back = JOY_MIDPOINT + grind_depth_scaled;
            effectScaling = scaleRangeValue(joyValues.fb, grind_point_back, grind_point_back + grindPushbackScalingRange);
        }
        rumblePushback.lMagnitude = FFB_MAX * effectScaling * clutchPercent * -1; 
        devices->joystick->updateEffect("rumblePushback");
        long smoothedRPM = long(grindRPM) - long(grindRPM) % 10;

        rumble.dwPeriod = 6e7 / std::abs(smoothedRPM);
        rumble.dwMagnitude = static_cast<unsigned long>(grind_strength * clutchPercent * std::abs(effectScaling));

        devices->joystick->updateEffect("rumble");
    }
    else {

        if (rumble.dwMagnitude != 0) {
            rumble.dwMagnitude = 0;
            devices->joystick->updateEffect("rumble");
        }
        if (rumblePushback.lMagnitude != 0) {
            rumblePushback.lMagnitude = 0;
            devices->joystick->updateEffect("rumblePushback");
        }
    }
}

void HShifterSynchroGuard::grindingStateChanged(GrindingState newState) {
    grindingState = newState;
}

void HShifterSynchroGuard::updateGrindEffectRPM(float newRPM) {
    grindRPM = newRPM;
}

void HShifterSynchroGuard::setGrindEffectStrength(int value) {
    grind_strength = value * 100;    
}
