// ShiftLab adaptation 2026-12-13. Qt and external device transport removed. See PORT.md.
/*
Copyright (C) 2024-2026 Ken Monteith.

This file is part of Bonus FFB.

Bonus FFB is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or any later version.

Bonus FFB is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.

You should have received a copy of the GNU General Public License along with Bonus FFB. If not, see <https://www.gnu.org/licenses/>.
*/

HRESULT SlotGuard::start(DeviceConfiguration* devPtr, SlotPattern* spPtr) {
    devices = devPtr;
    slotPattern = spPtr;

    slotSpringEff.dwSize = sizeof(DIEFFECT);
    slotSpringEff.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    slotSpringEff.dwDuration = StallGate::durationUs;
    slotSpringEff.dwSamplePeriod = 0;
    slotSpringEff.dwGain = DI_FFNOMINALMAX;
    slotSpringEff.dwTriggerButton = DIEB_NOTRIGGER;
    slotSpringEff.dwTriggerRepeatInterval = 0;
    slotSpringEff.cAxes = 2;
    slotSpringEff.rgdwAxes = AXES;
    slotSpringEff.rglDirection = FORWARDBACK;
    slotSpringEff.lpEnvelope = 0;
    slotSpringEff.cbTypeSpecificParams = sizeof(DICONDITION) * 2;
    slotSpringConditions[0] = noSpring;
    slotSpringConditions[1] = noSpring;
    slotSpringEff.lpvTypeSpecificParams = &slotSpringConditions;
    slotSpringEff.dwStartDelay = 0;
    devices->joystick->addEffect("slotSpring", { GUID_Spring, &slotSpringEff });

    neutralSpringCondition.lOffset = slotPattern->getPositionPercentAsFFBOffset(neutral_spring_pos_pct);
    neutralSpringEff.dwSize = sizeof(DIEFFECT);
    neutralSpringEff.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    neutralSpringEff.dwDuration = StallGate::durationUs;
    neutralSpringEff.dwSamplePeriod = 0;
    neutralSpringEff.dwGain = DI_FFNOMINALMAX;
    neutralSpringEff.dwTriggerButton = DIEB_NOTRIGGER;
    neutralSpringEff.dwTriggerRepeatInterval = 0;
    neutralSpringEff.cAxes = 1;
    neutralSpringEff.rgdwAxes = &AXES[0];
    neutralSpringEff.rglDirection = &FORWARDBACK[0];
    neutralSpringEff.lpEnvelope = 0;
    neutralSpringEff.cbTypeSpecificParams = sizeof(DICONDITION);
    neutralSpringEff.lpvTypeSpecificParams = &neutralSpringCondition;
    neutralSpringEff.dwStartDelay = 0;
    devices->joystick->addEffect("neutralSpring", { GUID_Spring, &neutralSpringEff });

    detentSpringCondition.lOffset = slotPattern->getPositionPercentAsFFBOffset(neutral_spring_pos_pct);
    detentSpringEff.dwSize = sizeof(DIEFFECT);
    detentSpringEff.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    detentSpringEff.dwDuration = StallGate::durationUs;
    detentSpringEff.dwSamplePeriod = 0;
    detentSpringEff.dwGain = DI_FFNOMINALMAX;
    detentSpringEff.dwTriggerButton = DIEB_NOTRIGGER;
    detentSpringEff.dwTriggerRepeatInterval = 0;
    detentSpringEff.cAxes = 1;
    detentSpringEff.rgdwAxes = &AXES[1];
    detentSpringEff.rglDirection = &FORWARDBACK[0];
    detentSpringEff.lpEnvelope = 0;
    detentSpringEff.cbTypeSpecificParams = sizeof(DICONDITION);
    detentSpringEff.lpvTypeSpecificParams = &detentSpringCondition;
    detentSpringEff.dwStartDelay = 0;
    devices->joystick->addEffect("detentSpring", { GUID_Spring, &detentSpringEff });

    return DI_OK;
}

void SlotGuard::updateSlotGuardState(SlotState state) {
    // The sample immediately before a quick shift may be exactly at centre,
    // where the nearest slot is tagged as rear even for a forward shift.
    passed_through_neutral = (slot_state == SlotState::NEUTRAL || slot_state == SlotState::NEUTRAL_UNDER_SLOT);
    slot_state = state;
}

long SlotGuard::cornerRailStrength(double slot_pos_x) {

    double x0 = slot_pos_x, y0 = JOY_MIDPOINT;
    if (joyValues.lr < x0) {
        x0 -= slotPattern->roundingFactorAsJoystick();
    }
    else {
        x0 += slotPattern->roundingFactorAsJoystick();
    }
    if (joyValues.fb < y0) {
        y0 -= slotPattern->neutralRadius();
    }
    else {
        y0 += slotPattern->neutralRadius();
    }

    double x = joyValues.lr, y = joyValues.fb;

    double dx = x - x0;
    double dy = y - y0;

    double angle = std::atan2(dy, dx);

    double cosA = std::abs(std::cos(angle));

    float scaleY = scaleRangeValue(y, JOY_MIDPOINT, y0);

    // Blend out the gate entrances for small deviations on a lateral sweep.
    const double u=std::abs(y-JOY_MIDPOINT)/slotPattern->neutralRadius();
    const double blend=std::clamp((u-0.25)/0.75,0.,1.);
    return FFB_MAX * cosA * scaleY * blend;
}

void SlotGuard::updateSlotGuardEffects(int physicalX) {
    joyValues = devices->getJoystickValues();

    const Slot* nearest_slot = slotPattern->getNearestSlot(joyValues);

    // The closed half of a split column is a wall. Never pull into its detent.
    if ((!nearest_slot->isEnabled() || (!last_nearest_slot && !slotPattern->isUnderSlot(joyValues))) && !slotPattern->isInNeutral(joyValues)) {
        slotSpringConditions[0]=noSpring;
        slotSpringConditions[1]=keepFBCentered;
        slotSpringConditions[1].lOffset=0;
        slotSpringConditions[1].dwPositiveSaturation=slotSpringConditions[1].dwNegativeSaturation=10000;
        detentSpringCondition=noSpring;
        devices->joystick->updateEffect("slotSpring");
        devices->joystick->updateEffect("detentSpring");
        if(!nearest_slot->isEnabled())last_nearest_slot=nearest_slot;
        return;
    }
    if (!passed_through_neutral && last_nearest_slot != nearest_slot && (slot_state != SlotState::NEUTRAL && slot_state != SlotState::NEUTRAL_UNDER_SLOT)) {
        // Discard the previous gear's loaded detent for a rejected slot jump.
        detentSpringCondition=noSpring;
        devices->joystick->updateEffect("detentSpring");
        return;
    }
    last_nearest_slot = nearest_slot;

    // Use the same X target through a slot and its adjoining push-through wall.
    // For a seated gear, use all outward travel to load the original spring.
    double dividerSupport=0.;
    auto railTarget=[&](double centre){
        double delta=joystickPositionToFFBOffset(physicalX)-centre;
        if(physicalX>joyValues.lr){
            // Beyond normal rail travel, fade the extra offset back to the
            // original locked target. Never amplify a full reverse-column throw.
            double gap=slotPattern->getSlotSpacingAsJoystick();
            double distance=physicalX-joyValues.lr;
            double reach=slotPattern->roundingFactorAsJoystick();
            if(distance>reach)
                delta*=reach/distance*(1.-scaleRangeValue(distance,reach,gap));
        }
        return centre-1.3*delta;
    };

    if (nearest_slot->isEnabled() && slotPattern->isInCorner(*nearest_slot, joyValues)) {
        const long corner_strength = cornerRailStrength(slotPattern->slotPositionAsJoystick(*nearest_slot));
        slotSpringConditions[0].lPositiveCoefficient = corner_strength;
        slotSpringConditions[0].lNegativeCoefficient = corner_strength;
        double slot_pos_ffb = slotPattern->slotPositionAsFFBOffset(*nearest_slot);
        slotSpringConditions[0].lOffset = slot_pos_ffb + ((joystickPositionToFFBOffset(joyValues.lr) - slot_pos_ffb) * -1.3);
        // Within the channel, Core::applyY owns fore/aft centring.
        slotSpringConditions[1] = noSpring;
    }
    else if (nearest_slot->isEnabled() && slot_state == SlotState::SLOTTED) {

        slotSpringConditions[0] = keepLRCentered;
        double slot_pos_ffb = slotPattern->slotPositionAsFFBOffset(*nearest_slot);
        slotSpringConditions[0].lOffset = railTarget(slot_pos_ffb);
        slotSpringConditions[1] = noSpring;
    }
    else {
        if (slot_state == SlotState::NEUTRAL || !nearest_slot->isEnabled())
            slotSpringConditions[0] = noSpring;
        // At the divider centre the spring always targets neutral. Near a lip
        // only overtravel gets the full stiffness. Both sides meet continuously.
        const double weight=slotPattern->dividerWeight(*nearest_slot,joyValues,dividerSupport);
        slotSpringConditions[1] = keepFBCentered;
        auto& wall=slotSpringConditions[1];
        if(slotPattern->isInNeutral(joyValues)){
            wall.lPositiveCoefficient=wall.lNegativeCoefficient=std::lround(FFB_MAX*weight);
        }else{
            const int sign=joyValues.fb<JOY_MIDPOINT?-1:1;
            wall.lOffset=std::lround(sign*slotPattern->channelPercent*100*(1.-weight));
        }
    }

    if (slotPattern->shape && nearest_slot->isEnabled() &&
        (slot_state==SlotState::SLOTTED || slotPattern->isInCorner(*nearest_slot,joyValues))) {
        const double scale=slotPattern->railScale(*nearest_slot,joyValues);
        slotSpringConditions[0].lPositiveCoefficient*=scale;
        slotSpringConditions[0].lNegativeCoefficient*=scale;
    }

    if (slotPattern->hasSlotWall(SLOT_WALL_LEFT)) {
        const Slot* left_wall_slot = slotPattern->getWallSlot(SLOT_WALL_LEFT);
        double left_pattern_limit = slotPattern->getPatternLeftMinimumAsJoystick();
        double wall_taper_range = slotPattern->getSlotSpacingAsJoystick() / 5.0;
        if (joyValues.lr < slotPattern->slotPositionAsJoystick(*left_wall_slot) && joyValues.lr >= left_pattern_limit + wall_taper_range && (slot_state == SlotState::NEUTRAL || slot_state == SlotState::NEUTRAL_UNDER_SLOT)) {
            double left_wall_slot_pos_ffb = slotPattern->slotPositionAsFFBOffset(*left_wall_slot);
            slotSpringConditions[0] = keepLRCentered;
            slotSpringConditions[0].lOffset = left_wall_slot_pos_ffb + ((joystickPositionToFFBOffset(joyValues.lr) - left_wall_slot_pos_ffb) * -1.3);

            if (slot_state == SlotState::NEUTRAL || slot_state == SlotState::NEUTRAL_UNDER_SLOT) {

                double wall_scaling_range = slotPattern->getSlotSpacingAsJoystick() / 2.5;
                slotSpringConditions[0].lNegativeCoefficient = slotSpringConditions[0].lNegativeCoefficient * scaleRangeValue(joyValues.lr, left_pattern_limit + wall_taper_range, left_pattern_limit + wall_scaling_range);
                slotSpringConditions[0].lPositiveCoefficient = slotSpringConditions[0].lPositiveCoefficient * scaleRangeValue(joyValues.lr, left_pattern_limit + wall_taper_range, left_pattern_limit + wall_scaling_range);

            }
        }
    }
    if (slotPattern->hasSlotWall(SLOT_WALL_RIGHT)) {
        const Slot* right_wall_slot = slotPattern->getWallSlot(SLOT_WALL_RIGHT);
        double right_pattern_limit = slotPattern->getPatternRightMaximumAsJoystick();
        double wall_taper_range = slotPattern->getSlotSpacingAsJoystick() / 5.0;
        if (joyValues.lr > slotPattern->slotPositionAsJoystick(*right_wall_slot) && joyValues.lr <= right_pattern_limit - wall_taper_range && (slot_state == SlotState::NEUTRAL || slot_state == SlotState::NEUTRAL_UNDER_SLOT)) {
            double right_wall_slot_pos_ffb = slotPattern->slotPositionAsFFBOffset(*right_wall_slot);
            slotSpringConditions[0] = keepLRCentered;
            slotSpringConditions[0].lOffset = railTarget(right_wall_slot_pos_ffb);

            if (slot_state == SlotState::NEUTRAL || slot_state == SlotState::NEUTRAL_UNDER_SLOT) {

                double wall_scaling_range = slotPattern->getSlotSpacingAsJoystick() / 2.5;
                slotSpringConditions[0].lNegativeCoefficient = slotSpringConditions[0].lNegativeCoefficient * scaleRangeValue(joyValues.lr, right_pattern_limit - wall_taper_range, right_pattern_limit - wall_scaling_range);
                slotSpringConditions[0].lPositiveCoefficient = slotSpringConditions[0].lPositiveCoefficient * scaleRangeValue(joyValues.lr, right_pattern_limit - wall_taper_range, right_pattern_limit - wall_scaling_range);
            }
        }
    }

    if (!slotPattern->heldSlot && joyValues.lr < std::lround(slotPattern->getPatternLeftMinimumAsJoystick())) {
        slotSpringConditions[0] = keepLRCentered;
        double leftmost_pos_ffb = joystickPositionToFFBOffset(slotPattern->getPatternLeftMinimumAsJoystick());
        slotSpringConditions[0].lOffset = leftmost_pos_ffb + ((joystickPositionToFFBOffset(joyValues.lr) - leftmost_pos_ffb) * -1.3);
        if (nearest_slot->isEnabled())
        {
            slotSpringConditions[1] = noSpring;
        }
    }

    if(!slotPattern->heldSlot && joyValues.lr > std::lround(slotPattern->getPatternRightMaximumAsJoystick())) {
        slotSpringConditions[0] = keepLRCentered;
        double rightmost_pos_ffb = joystickPositionToFFBOffset(slotPattern->getPatternRightMaximumAsJoystick());
        slotSpringConditions[0].lOffset = rightmost_pos_ffb + ((joystickPositionToFFBOffset(joyValues.lr) - rightmost_pos_ffb) * -1.3);
        if (nearest_slot->isEnabled())
        {
            slotSpringConditions[1] = noSpring;
        }
    }

    // Use the idle single-axis Y effect as a fixed neutral spring only
    // between forward slots. No gear detent or drag at the channel edge.
    if(!slotPattern->isUnderSlot(joyValues)){
        const long k=-std::lround(6000*dividerSupport);
        detentSpringCondition=k ? DICONDITION{0,k,k,2500,2500,0} : noSpring;
        devices->joystick->updateEffect("slotSpring");
        devices->joystick->updateEffect("detentSpring");
        return;
    }

    // Anchor the end stop at the selected depth, independent of overtravel.
    if (nearest_slot != SLOT_NONE) {
        const double end = slotPattern->slotDepthAsJoystick(nearest_slot->orientation);
        if ((nearest_slot->isOrientationFwd() && joyValues.fb <= end) ||
            (nearest_slot->isOrientationBack() && joyValues.fb >= end)) {
            slotSpringConditions[1] = keepFBCentered;
            slotSpringConditions[1].lOffset = slotPattern->slotDepthAsFFBOffset(nearest_slot->orientation);
        }
    }
    devices->joystick->updateEffect("slotSpring");

    if (nearest_slot != SLOT_NONE) {
        DWORD priorMax=detentSpringCondition.dwPositiveSaturation;
        long priorBand=detentSpringCondition.lDeadBand;
        long detent_prior_offset = detentSpringCondition.lOffset;
        long detent_prior_strength = detentSpringCondition.lPositiveCoefficient;

        if (slotPattern->isInDetentZone(joyValues)) {

            detentSpringCondition.lOffset = slotPattern->slotDepthAsFFBOffset(nearest_slot->orientation);
            if (nearest_slot->isOrientationFwd() && joyValues.fb > slotPattern->slotDepthAsJoystick(nearest_slot->orientation)) {
                detentSpringCondition.lOffset += (slotPattern->slotDepthAsFFBOffset(nearest_slot->orientation) - joystickPositionToFFBOffset(joyValues.fb)) *1.7;

            }
            else if (nearest_slot->isOrientationBack() && joyValues.fb < slotPattern->slotDepthAsJoystick(nearest_slot->orientation)) {
                detentSpringCondition.lOffset += (slotPattern->slotDepthAsFFBOffset(nearest_slot->orientation) - joystickPositionToFFBOffset(joyValues.fb)) *1.7;
            }
            detentSpringCondition.lPositiveCoefficient = detent_spring_strength * -1;   
            detentSpringCondition.lNegativeCoefficient = detent_spring_strength * -1;

            detentSpringCondition.dwNegativeSaturation=mechanical_resistance_strength;
            detentSpringCondition.dwPositiveSaturation=mechanical_resistance_strength;
            detentSpringCondition.lDeadBand = 0;
        }
        else {

            detentSpringCondition.lOffset = 0;

            detentSpringCondition.lPositiveCoefficient = (mechanical_resistance_strength) ? -10000 : 0;
            detentSpringCondition.lNegativeCoefficient = (mechanical_resistance_strength) ? -10000 : 0;

            detentSpringCondition.dwNegativeSaturation = mechanical_resistance_strength;
            detentSpringCondition.dwPositiveSaturation = mechanical_resistance_strength;
            detentSpringCondition.lOffset = joystickPositionToFFBOffset(joyValues.fb) * -1;
            detentSpringCondition.lDeadBand = FFB_MAX * slotPattern->grind_zone_scale;

        }
        if (priorMax!=detentSpringCondition.dwPositiveSaturation || priorBand!=detentSpringCondition.lDeadBand || detent_prior_offset != detentSpringCondition.lOffset || detent_prior_strength != detentSpringCondition.lPositiveCoefficient)
        {
            devices->joystick->updateEffect("detentSpring");
        }
    }
}

// Recompute every tick, including rejected entries and closed-slot returns,
// so a previous rail target can never survive withdrawal into neutral.
void SlotGuard::updateNeutralSpring(int physicalX, bool seated) {
    const double scale = 1 - scaleRangeValue(std::abs(joyValues.fb-JOY_MIDPOINT),
        slotPattern->neutralRadius(), slotPattern->captureRadius());
    long strength = scale * neutral_spring_strength;
    long target = slotPattern->getPositionPercentAsFFBOffset(neutral_spring_pos_pct);
    const auto& rail = slotSpringConditions[0];
    if (seated && scale == 0 && std::abs(rail.lOffset) > FFB_MAX) {
        // DirectInput clips the requested anchor at the end of the axis.
        // Use the idle spring at that same fixed end for the missing pull.
        const long edge = rail.lOffset < 0 ? FFB_MINPOINT : FFB_MAXPOINT;
        const long travel = std::abs(joystickPositionToFFBOffset(physicalX) - edge);
        const long missing = std::abs(rail.lOffset - edge);
        const long k = rail.lPositiveCoefficient;
        if (travel > 0 && travel < FFB_MAX && k > 0) {
            // Limit the extra stiffness to one rail and the combined demand
            // to nominal full scale, before the existing master gain.
            strength = std::min({k, k * missing / travel, FFB_MAX * FFB_MAX / travel - k});
            target = edge;
        }
    }
    if (neutralSpringCondition.lOffset == target && neutralSpringCondition.lPositiveCoefficient == strength)return;
    neutralSpringCondition.lOffset = target;
    neutralSpringCondition.lPositiveCoefficient = neutralSpringCondition.lNegativeCoefficient = strength;
    devices->joystick->updateEffect("neutralSpring");
}
