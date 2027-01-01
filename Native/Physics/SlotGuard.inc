// ShiftLab adaptation 2026-12-13. Qt and external device transport removed. See THIRD_PARTY_NOTICES.md.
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
    slotSpringEff.dwDuration = StallGate::continuousUs;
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
    devices->joystick->addEffect("slotSpring", { GUID_Spring, &slotSpringEff, DIEP_TYPESPECIFICPARAMS | DIEP_NORESTART });

    neutralSpringCondition.lOffset = slotPattern->getPositionPercentAsFFBOffset(neutral_spring_pos_pct);
    neutralSpringEff.dwSize = sizeof(DIEFFECT);
    neutralSpringEff.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    neutralSpringEff.dwDuration = StallGate::continuousUs;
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
    devices->joystick->addEffect("neutralSpring", { GUID_Spring, &neutralSpringEff, DIEP_TYPESPECIFICPARAMS | DIEP_NORESTART });

    detentSpringCondition.lOffset = slotPattern->getPositionPercentAsFFBOffset(neutral_spring_pos_pct);
    detentSpringEff.dwSize = sizeof(DIEFFECT);
    detentSpringEff.dwFlags = DIEFF_CARTESIAN | DIEFF_OBJECTOFFSETS;
    detentSpringEff.dwDuration = StallGate::continuousUs;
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
    devices->joystick->addEffect("detentSpring", { GUID_Spring, &detentSpringEff, DIEP_TYPESPECIFICPARAMS | DIEP_NORESTART });

    return DI_OK;
}

void SlotGuard::updateSlotGuardState(SlotState state) {
    // The sample immediately before a quick shift may be exactly at centre,
    // where the nearest slot is tagged as rear even for a forward shift.
    passed_through_neutral = (slot_state == SlotState::NEUTRAL || slot_state == SlotState::NEUTRAL_UNDER_SLOT);
    slot_state = state;
}

// Bonus FFB corner projection. Both axes use the same origin at default width.
// Width edits move the X edge only. Neutral travel is independent of that edit.
std::pair<long,long> SlotGuard::cornerStrength(double centre,double band,double radius,bool square) {
    const double x=joyValues.lr, y=joyValues.fb;
    const double x0=centre+(x<centre?-1:1)*radius;
    const double y0=JOY_MIDPOINT+(y<JOY_MIDPOINT?-1:1)*slotPattern->neutralRadius();
    double angle;
    if(band>0){
        // Positive distances point into the slot (u) and towards neutral (v).
        // Rotate one spring vector, avoiding two full-strength axes at the lip.
        const double u=radius-std::abs(x-centre);
        const double v=slotPattern->neutralRadius()-std::abs(y-JOY_MIDPOINT);
        auto ease=[](double t){t=std::clamp(t,0.,1.);return t*t*(3.-2.*t);};
        // Over three band widths, move the blend outside the rail. This
        // preserves full lateral support inside the slot before the detent.
        const double across=ease((u+band)/(band*(2.-ease(-v/(3.*band)))));
        const double rightAngle=1.5707963267948966;
        angle=rightAngle-across*std::atan2(band,std::max(0.,v));
        if(v>0){
            const double reference=std::atan2(v,std::max(0.,u));
            angle+=(reference-angle)*ease(v/band);
        }
    }else angle=std::atan2(y-y0,x-x0);
    const float sx=scaleRangeValue(x,centre,x0);
    const float sy=scaleRangeValue(y,JOY_MIDPOINT,y0);
    // Standard concentrates the response at the edges of the square opening.
    // Keep the continuous rotation at the lip even for a square entrance.
    if(square)return {long(FFB_MAX*std::abs(std::cos(angle))*sy*sy),
                      long(FFB_MAX*std::abs(std::sin(angle))*sx*sx)};
    return {long(FFB_MAX*std::abs(std::cos(angle))*sy),
            long(FFB_MAX*std::abs(std::sin(angle))*sx)};
}

void SlotGuard::updateSlotGuardEffects(int physicalX,int resistance) {
    const long cap=resistance*100L;
    joyValues = devices->getJoystickValues();

    if(slotPattern->blockedColumn){
        // Return to the neutral lip without projecting raw X into a driving gear.
        last_nearest_slot=nullptr;
        slotSpringConditions[0]=noSpring;
        auto& wall=slotSpringConditions[1];
        wall=keepFBCentered;
        wall.lDeadBand=std::lround(slotPattern->channelPercent*100);
        wall.dwPositiveSaturation=wall.dwNegativeSaturation=FFB_MAX;
        detentSpringCondition=noSpring;
        devices->joystick->updateEffect("slotSpring");
        devices->joystick->updateEffect("detentSpring");
        return;
    }
    const Slot* nearest_slot = slotPattern->getNearestSlot(joyValues);

    const bool closed=!nearest_slot->isEnabled();
    const bool under=slotPattern->isUnderSlot(joyValues)!=nullptr;
    const bool ordinary=slotPattern->forwardNeighbour(*nearest_slot,joyValues);
    const bool divider=!under && ordinary;
    // Preserve the off-rail cold start guard for open slots.
    if (!closed && !last_nearest_slot && !under && !slotPattern->isInNeutral(joyValues)) {
        slotSpringConditions[0]=noSpring;
        slotSpringConditions[1]=keepFBCentered;
        slotSpringConditions[1].dwPositiveSaturation=slotSpringConditions[1].dwNegativeSaturation=10000;
        detentSpringCondition=noSpring;
        devices->joystick->updateEffect("slotSpring");
        devices->joystick->updateEffect("detentSpring");
        return;
    }
    if (!closed && !passed_through_neutral && last_nearest_slot != nearest_slot && (slot_state != SlotState::NEUTRAL && slot_state != SlotState::NEUTRAL_UNDER_SLOT)) {
        // Discard the previous gear's loaded detent for a rejected slot jump.
        detentSpringCondition=noSpring;
        devices->joystick->updateEffect("detentSpring");
        return;
    }
    last_nearest_slot = nearest_slot;

    // Use the same X target through a slot and its adjoining push-through wall.
    // For a seated gear, use all outward travel to load the original spring.
    auto railTarget=[&](double centre,double boost=1.3){
        double delta=joystickPositionToFFBOffset(physicalX)-centre;
        if(physicalX!=joyValues.lr){
            // Beyond normal rail travel, fade the extra offset back to the
            // original locked target. Never amplify a full reverse-column throw.
            double gap=slotPattern->getSlotSpacingAsJoystick();
            double distance=std::abs(double(physicalX)-joyValues.lr);
            double reach=slotPattern->roundingFactorAsJoystick();
            if(distance>reach)
                delta*=reach/distance*(1.-scaleRangeValue(distance,reach,gap));
        }
        return centre-boost*delta;
    };

    // Only angled entrances change the effective radius.
    // No blending on reverse, push-through walls, blank or held slots.
    double band=0;
    const double g=slotPattern->roundingFactorAsJoystick();
    const Slot* guide=nearest_slot;
    double radius=g;
    double guideBoost=1.3;
    bool mouth=false;
    if(ordinary){
        const double r=slotPattern->neutralRadius();
        const double room=.5*(slotPattern->getSlotSpacingAsJoystick()*.5-g);
        const double v=r-std::abs(joyValues.fb-JOY_MIDPOINT);
        double b=std::min(.18*std::min(g,r),room);
        if(slotPattern->entranceShape>=2){
            // Count the existing blend inside the bevel so the middle 40% or
            // 10% remains a full wall. Never squeeze the blend at a narrow tip.
            const double cut=2.*room*(slotPattern->entranceShape==2?.60:.90);
            const double toDetent=JOY_MIDPOINT*slotPattern->depth_scale*(1.-slotPattern->detent_zone_scale)-r;
            const double length=std::min(cut,toDetent);
            const double taper=length>0?std::clamp(1.+v/length,0.,1.):0.;
            double shift=0;
            const int source=slotPattern->sourceSlot;
            const int index=int(nearest_slot-slotPattern->slot_list.data());
            if(source>=0 && taper>0){
                // Widen the source exit and the diagonal destination on opposite rows.
                // forwardNeighbour already excluded reverse, closed and outer faces.
                const double distance=joyValues.lr-slotPattern->slotPositionAsJoystick(*nearest_slot);
                const int other=index+(distance>0?2:-2);
                const bool exitRow=(index%2)==(source%2);
                const int aligned=exitRow?source:(source^1);
                if(index==aligned || other==aligned){
                    const double halfGap=2.*room;
                    const double bias=halfGap*(SlotPattern::crossPercent*.02-1.);
                    const int narrow=exitRow?(index==aligned?other:index):aligned;
                    const double split=g+halfGap-bias*taper;
                    if(index==narrow && std::abs(distance)>split)
                        guide=&slotPattern->slot_list[other];
                    shift=guide==&slotPattern->slot_list[narrow]?-bias:bias;
                    b=std::min(b,.95*(cut-bias));
                    // Ease only the extra pull back to the source rail. Retain
                    // the ordinary spring at the lip and full support elsewhere.
                    if(exitRow && guide==&slotPattern->slot_list[source] && physicalX==joyValues.lr)
                        guideBoost*=1.-taper;
                }
            }
            radius+=(cut+shift-b)*taper;
        }
        const double u=radius-std::abs(joyValues.lr-slotPattern->slotPositionAsJoystick(*guide));
        mouth=radius>g && u>=0;
        if(u>-b && u<b && v<b && (v>-3.*b || u<0))band=b;
    }
    if (divider && !band && !mouth) {
        slotSpringConditions[0]=noSpring;
        slotSpringConditions[1]=keepFBCentered;
        slotSpringConditions[1].lOffset=long(-1.3*joystickPositionToFFBOffset(joyValues.fb));
    }
    else if (band || (mouth && slotPattern->isInNeutral(joyValues)) || (!closed && slotPattern->isInCorner(*nearest_slot,joyValues))) {
        const auto k=cornerStrength(slotPattern->slotPositionAsJoystick(*guide),band,radius,ordinary && slotPattern->entranceShape==0);
        auto& side=slotSpringConditions[0];
        auto& fore=slotSpringConditions[1];
        side=fore=noSpring;
        side.lPositiveCoefficient=side.lNegativeCoefficient=k.first;
        side.lOffset=railTarget(slotPattern->slotPositionAsFFBOffset(*guide),guideBoost);
        fore.lPositiveCoefficient=fore.lNegativeCoefficient=k.second;
        fore.lOffset=long(-1.3*joystickPositionToFFBOffset(joyValues.fb));
    }
    else if (nearest_slot->isEnabled() && (mouth || slot_state == SlotState::SLOTTED)) {

        slotSpringConditions[0] = keepLRCentered;
        double slot_pos_ffb = slotPattern->slotPositionAsFFBOffset(*guide);
        slotSpringConditions[0].lOffset = railTarget(slot_pos_ffb,guideBoost);
        slotSpringConditions[1] = noSpring;
    }
    else {
        if (slot_state == SlotState::NEUTRAL || !nearest_slot->isEnabled())
            slotSpringConditions[0] = noSpring;
        // At the divider centre the spring always targets neutral. Near a lip
        // only overtravel gets the full stiffness. Both sides meet continuously.
        const double weight=slotPattern->dividerWeight(*nearest_slot,joyValues);
        slotSpringConditions[1] = keepFBCentered;
        auto& wall=slotSpringConditions[1];
        if(closed){
            // Same spring on either side of the lip. At the column centre
            // the deadband spans neutral, narrowing towards the divider.
            wall.lDeadBand=std::lround(slotPattern->channelPercent*100*(1.-weight));
            wall.dwPositiveSaturation=wall.dwNegativeSaturation=FFB_MAX;
        }else if(slotPattern->isInNeutral(joyValues)){
            wall.lPositiveCoefficient=wall.lNegativeCoefficient=std::lround(FFB_MAX*weight);
        }else{
            const int sign=joyValues.fb<JOY_MIDPOINT?-1:1;
            wall.lOffset=std::lround(sign*slotPattern->channelPercent*100*(1.-weight));
        }
    }

    if (closed || slot_state==SlotState::NEUTRAL || slot_state==SlotState::NEUTRAL_UNDER_SLOT) {
        const bool left=slotPattern->hasSlotWall(SLOT_WALL_LEFT);
        if(const Slot* edge=slotPattern->getWallSlot(left?SLOT_WALL_LEFT:SLOT_WALL_RIGHT)){
            const double gap=slotPattern->getSlotSpacingAsJoystick();
            const double travel=(left?-1.:1.)*(joyValues.lr-slotPattern->slotPositionAsJoystick(*edge));
            if(travel>0 && travel<=gap*.8){
                auto& rail=slotSpringConditions[0];
                rail=keepLRCentered;
                rail.lOffset=railTarget(slotPattern->slotPositionAsFFBOffset(*edge));
                rail.lPositiveCoefficient=rail.lNegativeCoefficient=FFB_MAX*scaleRangeValue(travel,gap*.8,gap*.6);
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

    // No entry ramp at closed gates or across the dedicated reverse wall.
    if(closed || (!under && !divider)){
        detentSpringCondition=noSpring;
        devices->joystick->updateEffect("slotSpring");
        devices->joystick->updateEffect("detentSpring");
        return;
    }

    // Anchor the end stop at the selected depth, independent of overtravel.
    if (under) {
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

        if (under && slotPattern->isInDetentZone(joyValues)) {

            detentSpringCondition.lOffset = slotPattern->slotDepthAsFFBOffset(nearest_slot->orientation);
            if (nearest_slot->isOrientationFwd() && joyValues.fb > slotPattern->slotDepthAsJoystick(nearest_slot->orientation)) {
                detentSpringCondition.lOffset += (slotPattern->slotDepthAsFFBOffset(nearest_slot->orientation) - joystickPositionToFFBOffset(joyValues.fb)) *1.7;

            }
            else if (nearest_slot->isOrientationBack() && joyValues.fb < slotPattern->slotDepthAsJoystick(nearest_slot->orientation)) {
                detentSpringCondition.lOffset += (slotPattern->slotDepthAsFFBOffset(nearest_slot->orientation) - joystickPositionToFFBOffset(joyValues.fb)) *1.7;
            }
            detentSpringCondition.lPositiveCoefficient = detent_spring_strength * -1;   
            detentSpringCondition.lNegativeCoefficient = detent_spring_strength * -1;

            detentSpringCondition.dwNegativeSaturation=cap;
            detentSpringCondition.dwPositiveSaturation=cap;
            detentSpringCondition.lDeadBand = 0;
        }
        else {

            const long k=cap ? -FFB_MAX : 0;
            detentSpringCondition.lPositiveCoefficient = k;
            detentSpringCondition.lNegativeCoefficient = k;
            detentSpringCondition.dwNegativeSaturation = cap;
            detentSpringCondition.dwPositiveSaturation = cap;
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
void SlotGuard::updateNeutralSpring(int physicalX, bool seated, double centreMix) {
    const double scale = seated ? 0. : 1 - scaleRangeValue(std::abs(joystickPositionToFFBOffset(joyValues.fb)),
        0, FFB_MAX*slotPattern->depth_scale);
    long strength = centreMix * scale * neutral_spring_strength;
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
