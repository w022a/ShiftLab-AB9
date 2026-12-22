// ShiftLab adaptation 2026-12-13. Qt and external device transport removed. See PORT.md.
/*
Copyright (C) 2024-2026 Ken Monteith.

This file is part of Bonus FFB.

Bonus FFB is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or any later version.

Bonus FFB is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.

You should have received a copy of the GNU General Public License along with Bonus FFB. If not, see <https://www.gnu.org/licenses/>.
*/

#define SLOT_ORIENTATION_FORWARD true
#define SLOT_ORIENTATION_BACK false

#define SLOT_WALL_LEFT	0b01
#define SLOT_WALL_RIGHT 0b10

#define SLOT_NONE nullptr

enum class SlotState {
	UNKNOWN,
	NEUTRAL,
	NEUTRAL_UNDER_SLOT,
	SLOTTED
};

enum class DetentState {
	ENTERING_DETENT,
	DETENT_REACHED,
	EXITING_DETENT
};

struct PatternDef {
	std::string name;
	std::vector<int> slot_numbers;
	int wall_flags = 0;
	double neutral_spring_pos = 0.5;
};

// BonusFFB PresetPatterns, with 5+R at index zero. See Plugin/Layouts.cs.
static const std::vector<PatternDef> AllPatterns = {
    {"5+R",{1,2,3,4,5,0},0},
    {"R+4",{0,-1,1,2,3,4},SLOT_WALL_LEFT},
    {"R+5",{0,-1,1,2,3,4,5,-1},SLOT_WALL_LEFT},
    {"R+6",{0,-1,1,2,3,4,5,6},SLOT_WALL_LEFT},
    {"R+7",{0,-1,1,2,3,4,5,6,7,-1},SLOT_WALL_LEFT},
    {"R+8",{0,-1,1,2,3,4,5,6,7,8},SLOT_WALL_LEFT},
    {"R over 1+3",{0,1,2,3},0},
    {"R over 1+4",{0,1,2,3,4,-1},0},
    {"R over 1+5",{0,1,2,3,4,5},0},
    {"R over 1+6",{0,1,2,3,4,5,6,-1},0},
    {"R over 1+7",{0,1,2,3,4,5,6,7},0},
    {"R over 1+8",{0,1,2,3,4,5,6,7,8,-1},0},
    {"4+R",{1,2,3,4,-1,0},SLOT_WALL_RIGHT},
    {"6+R",{1,2,3,4,5,6,-1,0},SLOT_WALL_RIGHT},
    {"7+R",{1,2,3,4,5,6,7,0},SLOT_WALL_RIGHT},
    {"8+R",{1,2,3,4,5,6,7,8,-1,0},SLOT_WALL_RIGHT}
};
class Slot {
public:
	bool isEnabled() const {
		if (number != -1)
			return true;
		return false;
	}
	bool isOrientationFwd() const {
		return orientation == SLOT_ORIENTATION_FORWARD;
	}
	bool isOrientationBack() const {
		return orientation == SLOT_ORIENTATION_BACK;
	}
	int number = -1;
	double position_pct_nominal = 0;
	bool orientation = SLOT_ORIENTATION_FORWARD;

	bool operator==(const Slot& other) const {
		return (this->position_pct_nominal == other.position_pct_nominal) && (this->orientation == other.orientation);
	}
};

class SlotPattern  {

public:
	void setWidthScale(int);
	void setDepthScale(int);
	void setLeftOffset(int);
	void setRoundingFactor(int value) {
		rounding_factor = value * 0.01;
	}

	void setPattern(std::string);
	

	void setButtonZoneScale(int t) {
		button_zone_scale = double(t) * 0.01;
	}
	void setGrindZoneScale(int t) {
		grind_zone_scale = double(t) * 0.01;
	}
	void setDetentZoneScale(int t) {
		detent_zone_scale = double(t) * 0.01;
	}

public:
	void setSlotWalls(int wall_flags);
	bool hasSlotWall(int wall_flag);
	const Slot* getWallSlot(int wall_flag);
	double getSlotPositionAbsolute(Slot);
	double slotPositionAsJoystick(Slot);
	double slotPositionAsFFBOffset(Slot);
	double slotDepthAsJoystick(bool);
	double slotDepthAsFFBOffset(bool);
	bool isInNeutral(JoystickValues);
	bool isInCorner(Slot, JoystickValues);
	bool isInButtonZone(Slot, JoystickValues);
	bool isInGrindZone(JoystickValues);
	bool isInDetentZone(JoystickValues);
	const Slot* isUnderSlot(JoystickValues);
	const Slot* getNearestSlot(JoystickValues);
	Slot getLeftmostSlot(bool);
	Slot getRightmostSlot(bool);
	double getPatternLeftMinimumAsJoystick();
	double getPatternRightMaximumAsJoystick();
	double getSlotSpacingAsJoystick();
	double getPositionPercentAsFFBOffset(double pos_pct);

	std::string name;
	std::vector<Slot> slot_list;
	int slot_wall_flags = 0;

	double width_scale = 0.66;
	double depth_scale = 0.75;
	double left_offset = 0.0;

	double button_zone_scale = 0.35;
	double grind_zone_scale = 0.15;
	double detent_zone_scale = 0.25;
    // Set for one sample only, after confirming the same seated slot.
    const Slot* heldSlot=nullptr;
    double exitRadius=-1;
    bool inhibitDetent=false;

	double roundingFactorAsJoystick();
	double rounding_factor = 0.1;
    int shape=0;
    double channelPercent=20;
    double captureRadius() const {return JOY_MIDPOINT*depth_scale*(1.-detent_zone_scale);}
    double dividerWeight(const Slot&,JoystickValues,double& support);
    double railScale(const Slot& slot,JoystickValues joy);
    double neutralRadius() const {return JOY_MIDPOINT * channelPercent / 100.;}

	};
