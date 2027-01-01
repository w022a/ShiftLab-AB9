namespace ShiftLab {
    // One controller session, sampled on the input worker. Zero releases all buttons.
    internal sealed class ControllerRoute {
        int physical, button;
        long missingSince = -1, pulseUntil;
        bool strokeActive, fault;
        internal int Sample(long now, bool sequential, int gear, bool neutral, bool shared,
                            double speed, bool speedValid, int threshold, bool flushed, bool verified) {
            if (sequential) {
                if (neutral)
                    strokeActive = false;
                if (flushed) {
                    strokeActive = !neutral;
                    pulseUntil = 0;
                    return 0;
                }
                if (!neutral && !strokeActive && (gear == 1 || gear == -1)) {
                    strokeActive = true;
                    button = gear == 1 ? 9 : 10;
                    pulseUntil = now + 30;
                }
                return now < pulseUntil ? button : 0;
            }
            if (neutral) {
                fault = false;
                missingSince = -1;
                return physical = button = 0;
            }
            // An actual watchdog release requires verified continuity. Ordinary
            // startup, detent entry and re-entry need no prior neutral sample.
            if (flushed && (!verified || gear != physical || button == 0))
                fault = true;
            if (fault || gear < -1 || gear > 7)
                return physical = button = 0;
            if (gear == 0) {
                if (missingSince < 0)
                    missingSince = now;
                if (now - missingSince < 20)
                    return button;
                return physical = button = 0;
            }
            missingSince = -1;
            if (gear == physical && button != 0)
                return button;
            physical = gear;
            if (gear != -1)
                return button = gear;
            if (!shared)
                return button = 8;
            // Never guess the shared slot. Latch the first valid decision until withdrawal.
            if (!speedValid || !(speed >= 0 && speed < 1000))
                return button = 0;
            return button = speed >= threshold ? 6 : 8;
        }
    }
}
