// ShiftLab adaptation 2026-12-13. Qt and external device transport removed. See THIRD_PARTY_NOTICES.md.
/*
Copyright (C) 2024-2026 Ken Monteith.

This file is part of Bonus FFB.

Bonus FFB is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or any later version.

Bonus FFB is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.

You should have received a copy of the GNU General Public License along with Bonus FFB. If not, see <https://www.gnu.org/licenses/>.
*/

class HShifterSynchroGuard
{

public:
    HRESULT start(DeviceConfiguration*, SlotPattern*);
    void configureGrind(int strength,int rpm){
        grind_strength=strength*100;
        // Preserve the stored 10 RPM resolution of the original profiles.
        grindPeriod=60000000/(rpm-rpm%10);
    }
    void updateGrind(GrindingState state,int clutch);
	void engine(int magnitude,int period) {
        engineVibration.dwMagnitude = magnitude;
        engineVibration.dwPeriod = period;
        devices->joystick->updateEffect("engineVibration");
    }
private:
	DeviceConfiguration* devices = nullptr;
	SlotPattern* slotPattern = nullptr;

    int grind_strength=0;
    DWORD grindPeriod=40000;
    static constexpr int grindPushbackScalingRange=5000;

	DIEFFECT rumbleEff = {};
	DIEFFECT rumblePushbackEff = {};

	DIPERIODIC rumble = { 0, 0, 0, 40000 };
	DICONSTANTFORCE rumblePushback = { 0 };

    DIEFFECT engineVibrationEff = {};
    DIPERIODIC engineVibration = {0,0,0,30000};
};
