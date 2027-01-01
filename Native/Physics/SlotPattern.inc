// ShiftLab adaptation 2026-12-13. Qt and external device transport removed. See THIRD_PARTY_NOTICES.md.
/*
Copyright (C) 2024-2026 Ken Monteith.

This file is part of Bonus FFB.

Bonus FFB is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or any later version.

Bonus FFB is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.

You should have received a copy of the GNU General Public License along with Bonus FFB. If not, see <https://www.gnu.org/licenses/>.
*/

void SlotPattern::setPattern(const PatternDef& def) {
    slot_list.clear();
    const auto columns=def.slot_numbers.size()/2;
    for(size_t i=0;i<def.slot_numbers.size();++i){
        double centre=double(i/2)/(columns-1);
        slot_list.push_back({def.slot_numbers[i],centre,i%2==0});
    }
    setSlotWalls(def.wall_flags);
}

void SlotPattern::setSlotWalls(int t_flags) {
	slot_wall_flags = t_flags;

}

bool SlotPattern::hasSlotWall(int flag) {
	return slot_wall_flags & flag;
}

const Slot* SlotPattern::getWallSlot(int flag) {

	if (slot_wall_flags & SLOT_WALL_LEFT && flag == SLOT_WALL_LEFT)
		return &slot_list.at(2);
	else if (slot_wall_flags & SLOT_WALL_RIGHT && flag == SLOT_WALL_RIGHT)
		return &slot_list.at(slot_list.size() - 3);
	return nullptr;
}

void SlotPattern::setWidthScale(int t_scale) {

	width_scale = double(t_scale) * 0.01;

}

void SlotPattern::setDepthScale(int t_scale) {

	depth_scale = double(t_scale) * 0.01;

}

void SlotPattern::setLeftOffset(int t_offset) {
	left_offset = t_offset * 0.01;

}

double SlotPattern::getSlotPositionAbsolute(Slot slot) {

	double offset = (1 - width_scale) * left_offset;
	return offset + (slot.position_pct_nominal * width_scale);
}

double SlotPattern::slotPositionAsJoystick(Slot slot) {
	return getSlotPositionAbsolute(slot) * JOY_MAXPOINT;
}

double SlotPattern::slotPositionAsFFBOffset(Slot slot) {
	return (2 * FFB_MAX * getSlotPositionAbsolute(slot)) - FFB_MAX;
}

double SlotPattern::slotDepthAsJoystick(bool orientation) {
	if (orientation == SLOT_ORIENTATION_FORWARD)
		return JOY_MIDPOINT - (depth_scale * JOY_MIDPOINT);
	else
		return JOY_MIDPOINT + (depth_scale * JOY_MIDPOINT);
}

double SlotPattern::slotDepthAsFFBOffset(bool orientation) {
	if (orientation == SLOT_ORIENTATION_FORWARD)
		return depth_scale * FFB_MINPOINT;
	else
		return depth_scale * FFB_MAXPOINT;
}

// An open mouth has no divider force. Blend from its actual edge to the
// midpoint between rails, without creating extra dividers outside the pattern.
double SlotPattern::dividerWeight(const Slot& slot,JoystickValues joy) {
    if(joy.lr<getPatternLeftMinimumAsJoystick() || joy.lr>getPatternRightMaximumAsJoystick())return 0.;
    const double delta=joy.lr-slotPositionAsJoystick(slot);
    const double t=scaleRangeValue(std::abs(delta),roundingFactorAsJoystick(),getSlotSpacingAsJoystick()*.5);
    return t*t*(3.-2.*t);
}

// Exclude blank slots, reverse and push-through columns.
bool SlotPattern::forwardNeighbour(const Slot& slot,JoystickValues joy) {
    if(heldSlot || slot.number<=0 || !slot.isEnabled())return false;
    const double delta=joy.lr-slotPositionAsJoystick(slot);
    const int last=int(slot_list.size()/2)-1;
    const int col=int(std::lround(slot.position_pct_nominal*last));
    const int next=col+(delta>0?1:-1);
    if(next<0 || next>last || slot_list[2*next+slot.isOrientationBack()].number<=0 ||
       (hasSlotWall(SLOT_WALL_RIGHT) && std::max(col,next)==last) ||
       (hasSlotWall(SLOT_WALL_LEFT) && std::min(col,next)==0))return false;
    return slot_list[2*next+slot.isOrientationBack()].isEnabled();
}

double SlotPattern::roundingFactorAsJoystick() {
	return std::min(0.1 * JOY_MAXPOINT * (gateWidth / 100.), getSlotSpacingAsJoystick() * 0.45);
}

bool SlotPattern::isInNeutral(JoystickValues joyValues) {

	if (joyValues.fb >= JOY_MIDPOINT - neutralRadius() && joyValues.fb <= JOY_MIDPOINT + neutralRadius())
		return true;
	return false;
}

bool SlotPattern::isInCorner(Slot slot, JoystickValues joyValues) {

	if (joyValues.lr < slotPositionAsJoystick(slot) - roundingFactorAsJoystick() || joyValues.lr > slotPositionAsJoystick(slot) + roundingFactorAsJoystick())
		return false;

	if (slot.isOrientationFwd() && joyValues.fb >= JOY_MIDPOINT - neutralRadius() && joyValues.fb <= JOY_MIDPOINT)
		return true;
	else if (slot.isOrientationBack() && joyValues.fb >= JOY_MIDPOINT && joyValues.fb <= JOY_MIDPOINT + neutralRadius())
		return true;
	return false;
}

bool SlotPattern::isInGrindZone(JoystickValues joyValues) {
	if(isInNeutral(joyValues))return false;
	double grind_zone = JOY_MIDPOINT * grind_zone_scale;
	if (joyValues.fb < JOY_MIDPOINT && joyValues.fb <= JOY_MIDPOINT - grind_zone) {
		return true;
	}
	else if (joyValues.fb > JOY_MIDPOINT && joyValues.fb >= JOY_MIDPOINT + grind_zone) {
		return true;
	}
	return false;
}

bool SlotPattern::isInDetentZone(JoystickValues joyValues) {
	if(inhibitDetent)return false;
    if(exitRadius>=0)return std::abs(joyValues.fb-JOY_MIDPOINT)>=exitRadius;
    double zone = JOY_MIDPOINT * detent_zone_scale * depth_scale;
	if (joyValues.fb < JOY_MIDPOINT && joyValues.fb <= (slotDepthAsJoystick(SLOT_ORIENTATION_FORWARD)) + zone) {
		return true;
	}
	else if (joyValues.fb > JOY_MIDPOINT && joyValues.fb >= (slotDepthAsJoystick(SLOT_ORIENTATION_BACK)) - zone) {
		return true;
	}
	return false;
}

const Slot* SlotPattern::isUnderSlot(JoystickValues joyValues) {
    if(blockedColumn)return nullptr;
    if(heldSlot)return heldSlot;
    const double tolerance=roundingFactorAsJoystick();
	for (const auto& slot : slot_list) {
		if (!slot.isEnabled())	
			continue;
        double slot_position = slotPositionAsJoystick(slot);
		bool joy_orientation = (joyValues.fb < JOY_MIDPOINT) ? SLOT_ORIENTATION_FORWARD : SLOT_ORIENTATION_BACK;
		if (joyValues.lr >= slot_position - tolerance && joyValues.lr <= slot_position + tolerance) {
			if ((joy_orientation == SLOT_ORIENTATION_FORWARD && slot.isOrientationFwd()) || (joy_orientation == SLOT_ORIENTATION_BACK && slot.isOrientationBack())) {
				return &slot;
			}
		}

		if (slot == getLeftmostSlot(joy_orientation) && joyValues.lr <= getPatternLeftMinimumAsJoystick()) {
			return &slot;
		}
		else if (slot == getRightmostSlot(joy_orientation) && joyValues.lr >= getPatternRightMaximumAsJoystick()) {
			return &slot;
		}
	}
	return SLOT_NONE;
}

const Slot* SlotPattern::getNearestSlot(JoystickValues joyValues) {
    if(heldSlot)return heldSlot;
	double min_distance = JOY_MAXPOINT;
	bool joy_orientation = (joyValues.fb < JOY_MIDPOINT) ? SLOT_ORIENTATION_FORWARD : SLOT_ORIENTATION_BACK;
	const Slot* closest_slot = SLOT_NONE;

	for (const auto& slot : slot_list) {
		if (slot.orientation != joy_orientation)
			continue;
		double slot_distance = std::abs(joyValues.lr - slotPositionAsJoystick(slot));
		if (slot_distance < min_distance) {
			min_distance = slot_distance;
			closest_slot = &slot;
		}

	}
	return closest_slot;
}

Slot SlotPattern::getLeftmostSlot(bool orientation) {

	if (orientation == SLOT_ORIENTATION_FORWARD)
		return slot_list.front();
	return slot_list.at(1);
}

Slot SlotPattern::getRightmostSlot(bool orientation) {

	if (orientation == SLOT_ORIENTATION_FORWARD)
		return slot_list.at(slot_list.size() - 2);
	return slot_list.back();
}

double SlotPattern::getPatternLeftMinimumAsJoystick() {
	return slotPositionAsJoystick(slot_list.front());
}

double SlotPattern::getPatternRightMaximumAsJoystick() {
	return slotPositionAsJoystick(slot_list.back());
}

double SlotPattern::getSlotSpacingAsJoystick() {
	return slotPositionAsJoystick(slot_list[2]) - slotPositionAsJoystick(slot_list[0]);
}

double SlotPattern::getPositionPercentAsFFBOffset(double pos_pct) {
	double offset = (1 - width_scale) * left_offset;
	double pos_absolute = offset + (pos_pct * width_scale);
	return (2 * FFB_MAX * pos_absolute) - FFB_MAX;
}

