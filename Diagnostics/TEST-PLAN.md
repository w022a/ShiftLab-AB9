# Windows release checks

Use an attached, secured AB9 in Flight mode. Keep the path clear and the cutoff accessible. Do the controller and visibility tests with forces off. Stop if release is uncertain.

1. Back up the current installation and settings. Follow the [installation guide](../README.md#installation). Verify the version, author, dashboard and fonts. Hover over both strength controls and the geometry controls. Check the monitor for clipped text.
2. In 6+R select third for at least 15 seconds with no game open. Button 3 should remain lit in joy.cpl. Neutral should clear it. Check sequential up and down once per stroke.
3. Switch game profiles. Exit and restart SimHub. Confirm the virtual controller remains installed. Check the latest physical restore entry in the AB9 report after exit. With the base present, a verified restore ends with result 10.
4. Disable via the logo. Check physical visibility and the retained virtual device. Re-enable and check monitoring resumes with forces off.
5. On a test installation where rebinding is acceptable, disable ShiftLab through SimHub. Confirm only the owned slot is removed. Re-enable and check automatic installation. Check driver.log if Windows requests a restart or setup is cancelled.
6. Confirm existing profiles load, including favourites and saved pedal configuration. Save a copy and reload it. Verify that obsolete output bindings are absent and tuning is unchanged.
7. With a clear lever path and 5% overall force, check engagement, the 4→5 shift and Stop Forces. Stop immediately if the lever oscillates. Do not deliberately induce a device fault.
8. Keep recovery tests separate from normal use. The script's option 1 verifies visibility, option 2 removes the virtual controller and option 3 does both. Close SimHub and games first. Keep the backup if verification fails.

For port conflicts, run Watch-AB9Port.ps1 without arguments to identify the device. Redact local paths, account and device identifiers before sharing logs.
