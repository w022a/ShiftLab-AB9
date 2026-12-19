// ShiftLab adaptation 2026-12-13. Qt and external device transport removed. See PORT.md.
/*
Copyright (C) 2024-
Ken Monteith.

This file is part of Bonus FFB.

Bonus FFB is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, either version 3 of the License, or any later version.

Bonus FFB is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License for more details.

You should have received a copy of the GNU General Public License along with Bonus FFB. If not, see <https://www.gnu.org/licenses/>.
*/

void HShifterStateManager::start(DeviceConfiguration* d, SlotPattern* spPtr) {
    devices = d;

    slotPattern = spPtr;
}

void HShifterStateManager::update() {
    joystick = devices->getJoystickValues();

    updateSlotState();
    updateButtonZoneState();
    updateSynchroState();
    updateGrindingState();
}

void HShifterStateManager::updateSlotState() {
    SlotState newState = SlotState::UNKNOWN;
    const Slot* newSlot = slotPattern->isUnderSlot(joystick);

    bool in_neutral = slotPattern->isInNeutral(joystick);
    if (in_neutral && newSlot != SLOT_NONE) {
        newState = SlotState::NEUTRAL_UNDER_SLOT;
    }
    else if (in_neutral) {
        newState = SlotState::NEUTRAL;
    }
    else if (newSlot != SLOT_NONE) {
        newState = SlotState::SLOTTED;
    }

    bool disallowShift = (newState == SlotState::SLOTTED && slotState == SlotState::SLOTTED && slot != newSlot);
    if (newState != SlotState::UNKNOWN && (newState != slotState || slot != newSlot) && !disallowShift) {
        slotState = newState;
        slot = newSlot;

    }
}

void HShifterStateManager::updateButtonZoneState() {
    int newState = 0;
    if (slot != nullptr && slotState == SlotState::SLOTTED && slot == slotPattern->isUnderSlot(joystick)) {
        if (slotPattern->isInDetentZone(joystick)) {
            newState = slot->number + 1;
        }
    }

    if (buttonZoneState != newState && (!buttonZoneState || !newState)) { 
        buttonZoneState = newState;

}
}

void HShifterStateManager::updateSynchroState() {
    SynchroState newState = SynchroState::UNKNOWN;
    // Depth alone can cross the ordinary detent during a sideways slip.
    // Only an accepted gear may put the synchroniser into withdrawal.
    if (buttonZoneState != 0) {
        newState = SynchroState::IN_SYNCH;
    }
    else if (!slotPattern->isInNeutral(joystick) && (synchroState == SynchroState::IN_SYNCH || synchroState == SynchroState::EXITING_SYNCH) && slotPattern->isInGrindZone(joystick)) {

        newState = SynchroState::EXITING_SYNCH;
    }
    else {

        newState = SynchroState::ENTERING_SYNCH;
    }
    if (synchroState != newState)
    {

        synchroState = newState;

    }
}

void HShifterStateManager::updateGrindingState() {
    GrindingState newGrindingState = GrindingState::OFF;
    if (synchroState == SynchroState::ENTERING_SYNCH && slotState == SlotState::SLOTTED &&
        slot && slotPattern->isUnderSlot(joystick)==slot && slotPattern->isInGrindZone(joystick)) {
        if (joystick.fb < JOY_MIDPOINT)
            newGrindingState = GrindingState::GRINDING_FWD;
        else
            newGrindingState = GrindingState::GRINDING_BACK;
    }
    if (newGrindingState != grindingState)
    {
        grindingState = newGrindingState;

    }
}