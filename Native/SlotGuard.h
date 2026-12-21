// ShiftLab adaptation 2026-12-13. Qt and external device transport removed. See PORT.md.
/*
Copyright (C) 2024-2026 Ken Monteith.

This file is part of Bonus FFB.

Bonus FFB is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or any later version.

Bonus FFB is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.

You should have received a copy of the GNU General Public License along with Bonus FFB. If not, see <https://www.gnu.org/licenses/>.
*/

class SlotGuard {

public:
	HRESULT start(DeviceConfiguration*, SlotPattern*);

public:
	void updateSlotGuardEffects(int physicalX);
    void updateNeutralSpring(int physicalX, bool seated);
	void updateSlotGuardState(SlotState);
	void setNeutralSpringStrength(int value) {
		neutral_spring_strength = value * 100;	
	}
	void setNeutralSpringPosition(double value) {
		neutral_spring_pos_pct = value;	
	}
	void setDetentSpringStrength(int value) {
		detent_spring_strength = value * 100; 

	}
	void setMechanicalResistance(int value) {
		mechanical_resistance_strength = value * 100;

	}

public:

private:
	long cornerRailStrength(double);
	const Slot* last_nearest_slot = nullptr;
	bool passed_through_neutral = true;

	DeviceConfiguration* devices = nullptr;
	SlotPattern* slotPattern = nullptr;
	SlotState slot_state = SlotState::NEUTRAL;

	JoystickValues joyValues;

	DIEFFECT slotSpringEff = {};

	DICONDITION noSpring = { 0, 0, 0 };
	DICONDITION keepFBCentered = { 0, DI_FFNOMINALMAX, DI_FFNOMINALMAX };
	DICONDITION keepLRCentered = { 0, DI_FFNOMINALMAX, DI_FFNOMINALMAX };
	DICONDITION slotSpringConditions[2] = { noSpring, noSpring };

	DIEFFECT neutralSpringEff = {};
	double neutral_spring_pos_pct = 0.5;
	long neutral_spring_strength = 0;
	DICONDITION neutralSpringCondition = { 0, neutral_spring_strength, neutral_spring_strength };

	long detent_spring_strength = 0;
	long mechanical_resistance_strength = 0;
	DIEFFECT detentSpringEff = {};
	DICONDITION detentSpringCondition = { 0, 0, 0 };

	bool rangeOverride = false;
};
