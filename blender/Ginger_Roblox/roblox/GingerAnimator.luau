--!nonstrict
-- GingerAnimator : machine a etats d'animation de GINGER (quadrupede).
-- * Locomotion (Idle/Walk/Trot/Run/Sprint/Sneak) sur une couche continue, choisie par la vitesse.
-- * Combat / reactions joues PAR-DESSUS (priorite plus haute) : la locomotion n'est jamais detruite,
--   elle reprend sous l'action quand celle-ci se termine (fondu de sortie).
-- * Aucune animation ne deplace la racine : le script de jeu deplace le personnage.
local RunService = game:GetService("RunService")
local Config = require(script.Parent.GingerConfig)

local CATEGORY_RANK = { locomotion = 0, personnalite = 0, air = 1, combat = 2, reaction = 3, apparition = 4 }
local HOLD_ON_END = { Jump = true, Fall = true } -- figent la derniere pose jusqu'a l'etat suivant
local GAME_DRIVEN_EXIT = { Jump = true, PounceAttack = true, GrabHold = true, Fall = false }

export type GingerAnimator = {
	Model: Model,
	Tracks: { [string]: AnimationTrack },
	Locomotion: string,
	Action: string?,
	OnVFX: BindableEvent,
	Sneaking: boolean,
	Play: (self: GingerAnimator, name: string) -> boolean,
	SetSpeed: (self: GingerAnimator, studsPerSecond: number) -> (),
	Destroy: (self: GingerAnimator) -> (),
}

local Animator = {}
Animator.__index = Animator

local function fadeFor(from: string?, to: string): number
	local t = Config.Transitions
	if from and t[from] and t[from][to] then
		return t[from][to]
	end
	if t["*"] and t["*"][to] then
		return t["*"][to]
	end
	return Config.DefaultFade
end

function Animator.new(model: Model)
	local self = setmetatable({}, Animator) :: any
	self.Model = model
	self.Tracks = {}
	self.Locomotion = "Idle"
	self.Action = nil
	self.Sneaking = false
	self.OnVFX = Instance.new("BindableEvent") -- :Fire(effectName, attachKey)
	local controller = model:FindFirstChildOfClass("AnimationController") or model:FindFirstChildOfClass("Humanoid")
	if not controller then
		controller = Instance.new("AnimationController")
		controller.Parent = model
	end
	local animator = controller:FindFirstChildOfClass("Animator") or Instance.new("Animator")
	animator.Parent = controller
	for name, info in Config.Anims do
		local a = Instance.new("Animation")
		a.Name = name
		a.AnimationId = Config.AnimationIds[name]
		local track = (animator :: any):LoadAnimation(a)
		track.Looped = info.Looped
		track.Priority = info.Priority
		self.Tracks[name] = track
	end
	self.Tracks.Idle:Play(0)
	self._lastT = {}
	self._conn = RunService.Heartbeat:Connect(function()
		self:_step()
	end)
	return self
end

-- Une action peut-elle interrompre l'action en cours ?
function Animator:_canInterrupt(newName: string): boolean
	local cur = self.Action
	if not cur then
		return true
	end
	local curInfo, newInfo = Config.Anims[cur], Config.Anims[newName]
	-- les reactions (coup, chute) passent toujours devant le combat et le deplacement
	if CATEGORY_RANK[newInfo.Category] > CATEGORY_RANK[curInfo.Category] then
		return true
	end
	-- enchainements prevus par la table de transitions (ex. ScratchAttack -> DoubleClawCombo)
	if Config.Transitions[cur] and Config.Transitions[cur][newName] then
		return true
	end
	local after = curInfo.InterruptibleAfter
	if after == nil then
		return false
	end
	return self.Tracks[cur].TimePosition >= after
end

function Animator:Play(name: string): boolean
	local info = Config.Anims[name]
	assert(info, "Animation inconnue : " .. name)
	if info.Category == "locomotion" or info.Category == "personnalite" then
		if self.Action then
			return false -- la locomotion reprendra sous l'action a sa fin
		end
		if name ~= self.Locomotion then
			local fade = fadeFor(self.Locomotion, name)
			self.Tracks[self.Locomotion]:Stop(fade)
			self.Tracks[name]:Play(fade)
			self.Locomotion = name
		end
		return true
	end
	if not self:_canInterrupt(name) then
		return false
	end
	local from = self.Action or self.Locomotion
	local fade = fadeFor(from, name)
	if self.Action then
		self.Tracks[self.Action]:Stop(fade)
	end
	local tr = self.Tracks[name]
	tr:Play(fade)
	tr:AdjustSpeed(1)
	self.Action = name
	self._lastT[name] = 0
	return true
end

-- Choix automatique de la locomotion selon la vitesse horizontale (studs/s).
function Animator:SetSpeed(v: number)
	local target
	if self.Sneaking and v > 0.1 then
		target = "Sneak"
	elseif v < 0.15 then
		target = (self.Locomotion == "LookAround" or self.Locomotion == "Groom") and self.Locomotion or "Idle"
	elseif v < 4 then
		target = "Walk"
	elseif v < 8 then
		target = "Trot"
	elseif v < 14 then
		target = "Run"
	else
		target = "Sprint"
	end
	-- arret brutal : de Walk/Trot/Run/Sprint a l'arret
	if target == "Idle" and (self.Locomotion == "Run" or self.Locomotion == "Sprint" or self.Locomotion == "Trot") then
		self:Play("SuddenStop")
	end
	self:Play(target)
	-- la cadence suit la vitesse reelle (pas de glissement des pattes)
	local ref = { Walk = 2.5, Trot = 6, Run = 11, Sprint = 17, Sneak = 1.2 }
	local tr = self.Tracks[self.Locomotion]
	if ref[self.Locomotion] then
		tr:AdjustSpeed(math.clamp(v / ref[self.Locomotion], 0.6, 1.5))
	end
end

function Animator:_step()
	local name = self.Action
	if not name then
		return
	end
	local tr = self.Tracks[name]
	local t = tr.TimePosition
	local last = self._lastT[name] or 0
	-- evenements d'effets visuels
	for _, ev in Config.VFXEvents[name] or {} do
		if last < ev.Time and t >= ev.Time then
			self.OnVFX:Fire(ev.Effect, ev.At)
		end
	end
	for _, w in Config.ClawWindows[name] or {} do
		local active = t >= w.From and t <= w.To
		self.OnVFX:Fire(active and "ClawTrailOn" or "ClawTrailOff", "paw_" .. w.Leg)
	end
	self._lastT[name] = t
	-- fin d'une action non bouclee
	local info = Config.Anims[name]
	if not info.Looped and t >= info.Length - 0.02 then
		if HOLD_ON_END[name] then
			tr:AdjustSpeed(0) -- pose figee (en l'air / au sol) : le jeu declenchera Landing / GetUp
		elseif not GAME_DRIVEN_EXIT[name] then
			self.Action = nil
			local exitTo = info.ExitTo
			tr:Stop(fadeFor(name, exitTo))
			local exitInfo = Config.Anims[exitTo]
			if exitInfo and exitInfo.Category ~= "locomotion" and exitInfo.Category ~= "personnalite" then
				self:Play(exitTo) -- ex. Grab -> GrabHold, Fall -> GetUp
			end
		end
	end
end

-- A appeler par le jeu : fin de la saisie
function Animator:ReleaseGrab()
	if self.Action == "GrabHold" then
		self:Play("GrabRelease")
	end
end

function Animator:Destroy()
	self._conn:Disconnect()
	for _, tr in self.Tracks do
		tr:Stop(0)
	end
	self.OnVFX:Destroy()
end

return Animator
