# SilksongAutomasher

This branch aims to remove fps dependencies from textboxes entirely, with a few frames (1-3) of inaccuracy.

Mash Modes:  
Disabled - Like it says, the automasher will not affect anything while in this mode.  
PerfectHumanMash - Runs the dialogue with mashing fps dependencies at perfect speed, matching what a human could do in the best case without the automasher. The mash button does not need to be held.  
Enabled - Applies a mash every X number of milliseconds (while accounting for fps dependencies) while a mashing button is held, specified by the "Mashing Delay" setting. When not in this mode, the mashing delay does nothing.  

Mashing Delay:
The amount of time between mashes to apply when the Mash Mode is set to enabled. Mashes only apply when a dialogue-progressing input is pushed. This setting affects nothing when Mash Mode is Disabled or PerfectHumanMash.  

Extra Log Information:  
Prints extra information to your BepInEx log regarding timing textboxes. To open your BepInEx log, go to your mod profile folder > BepInEx > LogOutput.log.  
To have the log open while playing (to see the timings in real time), first go to your mod profile > BepInEx > config > BepInEx.cfg.  
Then, scroll down a little to the `Logging.Console` section, and change the `Enabled` setting to `true`.
