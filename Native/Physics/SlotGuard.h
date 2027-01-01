// ShiftLab adaptation 2026-12-13. Qt and external device transport removed. See THIRD_PARTY_NOTICES.md.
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
	void updateSlotGuardEffects(int physicalX,int resistance);
    void updateNeutralSpring(int physicalX, bool seated, double centreMix);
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
private:
	std::pair<long,long> cornerStrength(double centre,double band,double radius,bool square);
	const Slot* last_nearest_slot = nullptr;
	bool passed_through_neutral = true;

	DeviceConfiguration* devices = nullptr;
	SlotPattern* slotPattern = nullptr;
	SlotState slot_state = SlotState::NEUTRAL;

	JoystickValues joyValues;

	DIEFFECT slotSpringEff = {};

	DICONDITION noSpring = {};
	DICONDITION keepFBCentered = { 0, DI_FFNOMINALMAX, DI_FFNOMINALMAX, 0, 0, 0 };
	DICONDITION keepLRCentered = { 0, DI_FFNOMINALMAX, DI_FFNOMINALMAX, 0, 0, 0 };
	DICONDITION slotSpringConditions[2] = { noSpring, noSpring };

	DIEFFECT neutralSpringEff = {};
	double neutral_spring_pos_pct = 0.5;
	long neutral_spring_strength = 0;
	DICONDITION neutralSpringCondition = { 0, neutral_spring_strength, neutral_spring_strength, 0, 0, 0 };

	long detent_spring_strength = 0;
	DIEFFECT detentSpringEff = {};
	DICONDITION detentSpringCondition = {};

	
};
