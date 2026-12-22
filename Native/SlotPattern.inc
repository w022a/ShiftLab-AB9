// ShiftLab adaptation 2026-12-13. Qt and external device transport removed. See PORT.md.
/*
Copyright (C) 2024-2026 Ken Monteith.

This file is part of Bonus FFB.

Bonus FFB is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or any later version.

Bonus FFB is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.

You should have received a copy of the GNU General Public License along with Bonus FFB. If not, see <https://www.gnu.org/licenses/>.
*/

void SlotPattern::setPattern(std::string patternName) {

	for (const auto& item : AllPatterns) {
        const auto& slotDef=item.second;
		if (slotDef.name == patternName) {
			name = patternName;
			slot_list.clear();
			int full_slot_ct = slotDef.slot_numbers.size() / 2;
			bool orientation = SLOT_ORIENTATION_FORWARD;
			for (int i = 0; i < slotDef.slot_numbers.size(); i++) {
				double position_pct = double(i / 2) / (full_slot_ct - 1);
				slot_list.push_back({ slotDef.slot_numbers[i], position_pct, orientation });
				orientation = !orientation;
			}
			setSlotWalls(slotDef.wall_flags);

		}
	}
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

// Shift Lab 0.28. Relieve only the lateral rail at an open mouth.
 // No change to corner tests, gear capture, detents, or the reverse boundary.
double SlotPattern::railScale(const Slot& slot,JoystickValues joy) {
    if(!shape || slot.number<=0)return 1.;
    const double delta=joy.lr-slotPositionAsJoystick(slot);
    const double spacing=getSlotSpacingAsJoystick();
    const double distance=std::abs(delta);
    if(distance<1 || distance>=spacing*.5)return 1.;
    const double y=std::abs(joy.fb-JOY_MIDPOINT);
    const double span=std::min(.20*JOY_MIDPOINT,captureRadius()-neutralRadius());
    if(span<=0 || y>=neutralRadius()+span)return 1.;
    // Rounded works towards a neighbouring forward-gear column.
    // Angled relieves the facing edges of consecutive forward gears in adjacent columns.
    const int column=int(std::lround(slot.position_pct_nominal*(slot_list.size()/2-1)));
    const int next=column+(delta>0?1:-1);
    if(next<0 || next>=int(slot_list.size()/2))return 1.;
    // Preserve both faces of the 7/R push-through gate, including 6 to 7.
    if(hasSlotWall(SLOT_WALL_RIGHT) && std::max(column,next)==int(slot_list.size()/2)-1)return 1.;
    const int a=slot_list[next*2].number,b=slot_list[next*2+1].number;
    if(a<=0 && b<=0)return 1.;
    if(shape>=2){
        auto adjacent=[&](int gear){return gear>0 && std::abs(gear-slot.number)==1;};
        if(!adjacent(a)&&!adjacent(b))return 1.;
    }
    const double t=std::clamp((y-neutralRadius())/span,0.,1.);
    const double easing=shape==1 ? 1.-t*t*(3.-2.*t) : 1.-t;
    // Fade relief before the midpoint so the divider retains full resistance.
    const double edge=std::clamp((.5-distance/spacing)/.20,0.,1.);
    const double relief=shape==3 ? .225 : .15;
    return std::max(0.,1.-relief*spacing*easing*edge/distance);
}

// An open mouth has no divider force. Blend from its actual edge to the
// midpoint between rails, without creating extra dividers outside the pattern.
double SlotPattern::dividerWeight(const Slot& slot,JoystickValues joy) {
    if(joy.lr<getPatternLeftMinimumAsJoystick() || joy.lr>getPatternRightMaximumAsJoystick())return 0.;
    const double delta=joy.lr-slotPositionAsJoystick(slot);
    const double t=scaleRangeValue(std::abs(delta),roundingFactorAsJoystick(),getSlotSpacingAsJoystick()*.5);
    const double wall=t*t*(3.-2.*t);
    // Leave the lip, blank slots, reverse and push-through columns alone.
    if(t<=.25 || slot.number<=0)return wall;
    const int last=int(slot_list.size()/2)-1;
    const int col=int(std::lround(slot.position_pct_nominal*last));
    const int next=col+(delta>0?1:-1);
    if(next<0 || next>last || slot_list[2*next+slot.isOrientationBack()].number<=0 ||
       (hasSlotWall(SLOT_WALL_RIGHT) && std::max(col,next)==last) ||
       (hasSlotWall(SLOT_WALL_LEFT) && std::min(col,next)==0))return wall;
    // Smooth shoulders with a flat central quarter of the divider.
    const double u=scaleRangeValue(t,.25,.75);
    const double support=u*u*(3.-2.*u);
    return wall+(1.-wall)*support;
}

double SlotPattern::roundingFactorAsJoystick() {
	return std::min(rounding_factor * JOY_MAXPOINT, getSlotSpacingAsJoystick() * 0.45);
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

bool SlotPattern::isInButtonZone(Slot slot, JoystickValues joyValues) {
	double button_zone = JOY_MIDPOINT * button_zone_scale;
	if (slot.isOrientationFwd() && joyValues.fb <= JOY_MIDPOINT - button_zone) {
		return true;
	}
	else if (slot.isOrientationBack() && joyValues.fb >= JOY_MIDPOINT + button_zone) {
		return true;
	}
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
		if (!slot.orientation == joy_orientation)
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

