--!strict
-- GENERE par src/gen_luau.py depuis src/transitions.py : ne pas editer a la main.
local Config = {}

-- Colle ici les AssetId de chaque animation apres import + publication dans Roblox Studio.
Config.AnimationIds = {
	Idle = "rbxassetid://0",
	Walk = "rbxassetid://0",
	Trot = "rbxassetid://0",
	Run = "rbxassetid://0",
	Sprint = "rbxassetid://0",
	Sneak = "rbxassetid://0",
	LookAround = "rbxassetid://0",
	Groom = "rbxassetid://0",
	SuddenStop = "rbxassetid://0",
	Jump = "rbxassetid://0",
	Landing = "rbxassetid://0",
	ScratchAttack = "rbxassetid://0",
	DoubleClawCombo = "rbxassetid://0",
	PounceAttack = "rbxassetid://0",
	BiteAttack = "rbxassetid://0",
	Grab = "rbxassetid://0",
	GrabHold = "rbxassetid://0",
	GrabRelease = "rbxassetid://0",
	HitReact = "rbxassetid://0",
	Stagger = "rbxassetid://0",
	Fall = "rbxassetid://0",
	GetUp = "rbxassetid://0",
	Spawn = "rbxassetid://0",
}

Config.Anims = {
	Idle = {Looped = true, Priority = Enum.AnimationPriority.Idle, Category = "locomotion", Length = 4.0, InterruptibleAfter = 0.0, ExitTo = "Idle"},
	Walk = {Looped = true, Priority = Enum.AnimationPriority.Movement, Category = "locomotion", Length = 1.2, InterruptibleAfter = 0.0, ExitTo = "Idle"},
	Trot = {Looped = true, Priority = Enum.AnimationPriority.Movement, Category = "locomotion", Length = 0.8, InterruptibleAfter = 0.0, ExitTo = "Idle"},
	Run = {Looped = true, Priority = Enum.AnimationPriority.Movement, Category = "locomotion", Length = 0.55, InterruptibleAfter = 0.0, ExitTo = "Idle"},
	Sprint = {Looped = true, Priority = Enum.AnimationPriority.Movement, Category = "locomotion", Length = 0.4, InterruptibleAfter = 0.0, ExitTo = "Run"},
	Sneak = {Looped = true, Priority = Enum.AnimationPriority.Movement, Category = "locomotion", Length = 2.0, InterruptibleAfter = 0.0, ExitTo = "Idle"},
	LookAround = {Looped = true, Priority = Enum.AnimationPriority.Idle, Category = "personnalite", Length = 3.0, InterruptibleAfter = 0.0, ExitTo = "Idle"},
	Groom = {Looped = true, Priority = Enum.AnimationPriority.Idle, Category = "personnalite", Length = 3.0, InterruptibleAfter = 0.0, ExitTo = "Idle"},
	SuddenStop = {Looped = false, Priority = Enum.AnimationPriority.Action, Category = "locomotion", Length = 0.5, InterruptibleAfter = 0.3, ExitTo = "Idle"},
	Jump = {Looped = false, Priority = Enum.AnimationPriority.Action, Category = "air", Length = 0.65, InterruptibleAfter = nil, ExitTo = "Landing"},
	Landing = {Looped = false, Priority = Enum.AnimationPriority.Action, Category = "air", Length = 0.5, InterruptibleAfter = 0.25, ExitTo = "Idle"},
	ScratchAttack = {Looped = false, Priority = Enum.AnimationPriority.Action2, Category = "combat", Length = 0.65, InterruptibleAfter = 0.4, ExitTo = "Idle"},
	DoubleClawCombo = {Looped = false, Priority = Enum.AnimationPriority.Action2, Category = "combat", Length = 1.1, InterruptibleAfter = 0.8, ExitTo = "Idle"},
	PounceAttack = {Looped = false, Priority = Enum.AnimationPriority.Action2, Category = "combat", Length = 1.0, InterruptibleAfter = nil, ExitTo = "Landing"},
	BiteAttack = {Looped = false, Priority = Enum.AnimationPriority.Action2, Category = "combat", Length = 0.7, InterruptibleAfter = 0.45, ExitTo = "Idle"},
	Grab = {Looped = false, Priority = Enum.AnimationPriority.Action2, Category = "combat", Length = 1.2, InterruptibleAfter = nil, ExitTo = "GrabHold"},
	GrabHold = {Looped = true, Priority = Enum.AnimationPriority.Action2, Category = "combat", Length = 2.0, InterruptibleAfter = 0.0, ExitTo = "GrabRelease"},
	GrabRelease = {Looped = false, Priority = Enum.AnimationPriority.Action2, Category = "combat", Length = 0.6, InterruptibleAfter = 0.35, ExitTo = "Idle"},
	HitReact = {Looped = false, Priority = Enum.AnimationPriority.Action3, Category = "reaction", Length = 0.45, InterruptibleAfter = nil, ExitTo = "Idle"},
	Stagger = {Looped = false, Priority = Enum.AnimationPriority.Action3, Category = "reaction", Length = 0.8, InterruptibleAfter = nil, ExitTo = "Idle"},
	Fall = {Looped = false, Priority = Enum.AnimationPriority.Action4, Category = "reaction", Length = 0.8, InterruptibleAfter = nil, ExitTo = "GetUp"},
	GetUp = {Looped = false, Priority = Enum.AnimationPriority.Action4, Category = "reaction", Length = 0.9, InterruptibleAfter = 0.7, ExitTo = "Idle"},
	Spawn = {Looped = false, Priority = Enum.AnimationPriority.Action4, Category = "apparition", Length = 5.2, InterruptibleAfter = nil, ExitTo = "Idle"},
}

-- fondus (s) : Transitions[de][vers] ; "*" = depuis n'importe quel etat
Config.Transitions = {
	["Idle"] = {Walk = 0.25, Jump = 0.1, Sneak = 0.3, ScratchAttack = 0.1, PounceAttack = 0.12, BiteAttack = 0.15, LookAround = 0.25, Groom = 0.4},
	["Walk"] = {Trot = 0.2, Idle = 0.3, SuddenStop = 0.1, Sneak = 0.3},
	["Trot"] = {Run = 0.2, Walk = 0.25, SuddenStop = 0.1},
	["Run"] = {Sprint = 0.15, Trot = 0.2, SuddenStop = 0.08, Jump = 0.08, ScratchAttack = 0.1, PounceAttack = 0.1, BiteAttack = 0.12},
	["Sprint"] = {Run = 0.2, SuddenStop = 0.08, Jump = 0.08},
	["SuddenStop"] = {Idle = 0.2},
	["Jump"] = {Landing = 0.05},
	["Landing"] = {Idle = 0.2, Run = 0.12},
	["Sneak"] = {PounceAttack = 0.1, Idle = 0.3},
	["ScratchAttack"] = {Idle = 0.2, Run = 0.15, DoubleClawCombo = 0.08},
	["DoubleClawCombo"] = {Idle = 0.2},
	["PounceAttack"] = {Landing = 0.05, Grab = 0.1},
	["Grab"] = {GrabHold = 0.15},
	["GrabHold"] = {GrabRelease = 0.1},
	["GrabRelease"] = {Idle = 0.2},
	["BiteAttack"] = {Idle = 0.2, Run = 0.15},
	["*"] = {HitReact = 0.05},
	["HitReact"] = {Stagger = 0.1, Idle = 0.2},
	["Stagger"] = {Idle = 0.25, Fall = 0.1},
	["Fall"] = {GetUp = 0.05},
	["GetUp"] = {Idle = 0.2},
	["LookAround"] = {Idle = 0.25},
	["Groom"] = {Idle = 0.4},
	["Spawn"] = {Idle = 0.25},
}
Config.DefaultFade = 0.2

Config.VFX = {
	RunDust = {color = "#E9D8BC", color_end = "#E9D8BC", transparency = {0.35, 1.0}, size = {0.18, 0.34}, lifetime = {0.3, 0.45}, speed = {0.8, 1.6}, count = 2, spread = 50, attach = "patte"},
	SpeedLines = {color = "#FFFFFF", color_end = "#FFFFFF", transparency = {0.45, 1.0}, size = {0.04, 0.04}, length = 1.2, lifetime = {0.12, 0.18}, speed = {14, 18}, rate = 22, attach = "corps, derriere"},
	JumpDust = {color = "#E9D8BC", color_end = "#E9D8BC", transparency = {0.3, 1.0}, size = {0.2, 0.36}, lifetime = {0.35, 0.45}, speed = {2.0, 3.0}, count = 8, spread = 180, attach = "pattes arriere"},
	LandDust = {color = "#E9D8BC", color_end = "#E9D8BC", transparency = {0.3, 1.0}, size = {0.25, 0.45}, lifetime = {0.4, 0.55}, speed = {2.2, 3.2}, count = 10, spread = 180, attach = "pattes avant"},
	PowerDust = {color = "#E9D8BC", color_end = "#E9D8BC", transparency = {0.25, 1.0}, size = {0.3, 0.55}, lifetime = {0.45, 0.6}, speed = {2.8, 4.0}, count = 14, spread = 180, attach = "pattes arriere"},
	PounceLandDust = {color = "#E9D8BC", color_end = "#E9D8BC", transparency = {0.3, 1.0}, size = {0.22, 0.4}, lifetime = {0.35, 0.5}, speed = {2.0, 3.0}, count = 8, spread = 180, attach = "pattes avant"},
	ClawTrail = {color = "#FFF4E6", color_end = "#F5B97A", transparency = {0.1, 1.0}, size = {0.06, 0.0}, lifetime = {0.18, 0.18}, count = 3, attach = "patte qui frappe (3 griffes paralleles)"},
	ImpactLines = {color = "#FFFFFF", color_end = "#FFFFFF", transparency = {0.0, 1.0}, size = {0.05, 0.05}, length = 0.3, lifetime = {0.12, 0.12}, speed = {4, 6}, count = 5, spread = 180, attach = "devant la patte"},
	BiteSpark = {color = "#FFFFFF", color_end = "#FFE9C2", transparency = {0.2, 1.0}, size = {0.08, 0.12}, lifetime = {0.18, 0.22}, speed = {1.5, 2.5}, count = 4, spread = 120, attach = "museau"},
	HitStars = {color = "#FFE066", color_end = "#FFE066", transparency = {0.0, 1.0}, size = {0.22, 0.28}, lifetime = {0.6, 0.6}, speed = {0, 0}, count = 3, orbit_radius = 0.45, orbit_speed = 360, attach = "au-dessus de la tete"},
	PotDust = {color = "#E9D8BC", color_end = "#E9D8BC", transparency = {0.35, 1.0}, size = {0.2, 0.35}, lifetime = {0.3, 0.45}, speed = {1.0, 2.0}, count = 4, spread = 180, attach = "pied du pot"},
	WheyBurst = {color = "#F3EEE4", color_end = "#FFFFFF", transparency = {0.1, 1.0}, size = {0.45, 0.9}, lifetime = {0.5, 0.8}, speed = {3.0, 5.0}, count = 20, spread = 60, attach = "bord du pot"},
	PowderShake = {color = "#F3EEE4", color_end = "#FFFFFF", transparency = {0.15, 1.0}, size = {0.3, 0.6}, lifetime = {0.45, 0.7}, speed = {2.5, 4.5}, count = 16, spread = 180, attach = "corps"},
	FallDust = {color = "#E9D8BC", color_end = "#E9D8BC", transparency = {0.3, 1.0}, size = {0.25, 0.5}, lifetime = {0.45, 0.6}, speed = {1.8, 2.8}, count = 12, spread = 180, attach = "flanc"},
}

Config.VFXEvents = {
	Jump = {{Time = 0.3, Effect = "JumpDust", At = "rear"}},
	Landing = {{Time = 0.08, Effect = "LandDust", At = "front"}},
	PounceAttack = {{Time = 0.35, Effect = "PowerDust", At = "rear"}, {Time = 0.74, Effect = "PounceLandDust", At = "front"}},
	ScratchAttack = {{Time = 0.38, Effect = "ImpactLines", At = "paw_FR"}},
	DoubleClawCombo = {{Time = 0.35, Effect = "ImpactLines", At = "paw_FL"}, {Time = 0.78, Effect = "ImpactLines", At = "paw_FR"}},
	BiteAttack = {{Time = 0.27, Effect = "BiteSpark", At = "muzzle"}},
	Grab = {{Time = 0.55, Effect = "BiteSpark", At = "paws_front"}},
	HitReact = {{Time = 0.05, Effect = "HitStars", At = "head"}},
	Fall = {{Time = 0.5, Effect = "HitStars", At = "head"}, {Time = 0.5, Effect = "FallDust", At = "chest"}},
	Spawn = {{Time = 0.5, Effect = "PotDust", At = "pot_base"}, {Time = 0.95, Effect = "PotDust", At = "pot_base"}, {Time = 1.35, Effect = "PotDust", At = "pot_base"}, {Time = 1.6, Effect = "WheyBurst", At = "pot_rim"}, {Time = 2.54, Effect = "LandDust", At = "front"}, {Time = 2.9, Effect = "PowderShake", At = "chest"}, {Time = 3.2, Effect = "PowderShake", At = "chest"}, {Time = 3.5, Effect = "PowderShake", At = "chest"}, {Time = 3.8, Effect = "PowderShake", At = "head"}},
}

Config.ClawWindows = {
	ScratchAttack = {{From = 0.18, To = 0.38, Leg = "FR"}},
	DoubleClawCombo = {{From = 0.15, To = 0.35, Leg = "FL"}, {From = 0.58, To = 0.78, Leg = "FR"}},
}

-- apparition : pot de whey (WheyPot.glb) pose derriere Ginger, poudre sur Ginger
Config.Spawn = {
	PotAnimationId = "rbxassetid://0", -- animation PotSpawn du pot, a publier comme les autres
	PotOffset = Vector3.new(0, 0, 4.1), -- studs, dans le repere de Ginger (+Z = derriere lui)
	Length = 5.2,
	GroundPowderTime = 8, -- s : la poudre tombee au sol (PowderFlakes) reste, puis disparait
	PowderFade = {2.9, 3.8}, -- la poudre disparait en fondu quand il se secoue
	PotFadeOut = 0.5, -- le pot disparait ensuite
}

return Config
