--!nonstrict
-- GingerVFX : recree les effets de GINGER avec les particules natives Roblox.
-- Les os importes (Bone herite d'Attachment) servent de points d'attache.
-- Usage :  local vfx = GingerVFX.new(model); animator.OnVFX.Event:Connect(function(e, at) vfx:Handle(e, at) end)
local Config = require(script.Parent.GingerConfig)

local DUST_TEX = "rbxasset://textures/particles/smoke_main.dds"
local SPARK_TEX = "rbxasset://textures/particles/sparkles_main.dds"
local STAR_TEX = "rbxasset://textures/particles/sparkles_main.dds" -- remplacer par une etoile cartoon a contour noir

local ATTACH = {
	rear = { "Paw_BL", "Paw_BR" },
	front = { "Paw_FL", "Paw_FR" },
	paws_front = { "Paw_FL", "Paw_FR" },
	muzzle = { "Jaw" },
	head = { "Head" },
	chest = { "Spine_02" },
	paw_FL = { "Paw_FL" },
	paw_FR = { "Paw_FR" },
}

local VFX = {}
VFX.__index = VFX

local function range(a: number, b: number) return NumberRange.new(a, b) end

local function makeEmitter(name: string, spec: any, parent: Instance): ParticleEmitter
	local e = Instance.new("ParticleEmitter")
	e.Name = name
	e.Enabled = false
	e.Color = ColorSequence.new(Color3.fromHex(spec.color), Color3.fromHex(spec.color_end))
	e.Transparency = NumberSequence.new(spec.transparency[1], spec.transparency[2])
	e.Size = NumberSequence.new({
		NumberSequenceKeypoint.new(0, spec.size[1]),
		NumberSequenceKeypoint.new(1, math.max(spec.size[2], 0.01)),
	})
	e.Lifetime = range(spec.lifetime[1], spec.lifetime[2])
	e.Speed = range(spec.speed and spec.speed[1] or 0, spec.speed and spec.speed[2] or 0)
	e.SpreadAngle = Vector2.new(spec.spread or 30, spec.spread or 30)
	e.Drag = 4
	e.LightEmission = 0
	e.Texture = if name == "HitStars" then STAR_TEX elseif name == "BiteSpark" or name == "ImpactLines" then SPARK_TEX else DUST_TEX
	e.EmissionDirection = Enum.NormalId.Top
	e.Acceleration = if string.find(name, "Dust") then Vector3.new(0, 1.5, 0) else Vector3.zero
	if name == "HitStars" then
		e.RotSpeed = range(spec.orbit_speed, spec.orbit_speed)
		e.LockedToPart = true
	end
	e.Parent = parent
	return e
end

function VFX.new(model: Model)
	local self = setmetatable({}, VFX) :: any
	self.Model = model
	self.Bones = {}
	for _, d in model:GetDescendants() do
		if d:IsA("Bone") then
			self.Bones[d.Name] = d
		end
	end
	self.Emitters = {} -- [effet][os] = emitter
	for effect, spec in Config.VFX do
		if effect == "ClawTrail" or effect == "SpeedLines" or effect == "WheyBurst" or effect == "PotDust" then
			continue -- traines, traits et effets du pot : geres a part (GingerSpawn)
		end
		self.Emitters[effect] = {}
		for _, boneName in { "Paw_BL", "Paw_BR", "Paw_FL", "Paw_FR", "Jaw", "Head", "Spine_02" } do
			local b = self.Bones[boneName]
			if b then
				self.Emitters[effect][boneName] = makeEmitter(effect, spec, b)
			end
		end
	end
	-- griffes : 3 Trails par patte avant
	self.Trails = {}
	local cs = Config.VFX.ClawTrail
	for _, paw in { "Paw_FL", "Paw_FR" } do
		local b = self.Bones[paw]
		if not b then
			continue
		end
		self.Trails[paw] = {}
		for i = -1, 1 do
			local a0, a1 = Instance.new("Attachment"), Instance.new("Attachment")
			a0.Position = Vector3.new(i * 0.06, 0, 0.0)
			a1.Position = Vector3.new(i * 0.06, 0.06, 0.0)
			a0.Parent, a1.Parent = b, b
			local tr = Instance.new("Trail")
			tr.Attachment0, tr.Attachment1 = a0, a1
			tr.Lifetime = cs.lifetime[1]
			tr.Color = ColorSequence.new(Color3.fromHex(cs.color), Color3.fromHex(cs.color_end))
			tr.Transparency = NumberSequence.new(cs.transparency[1], cs.transparency[2])
			tr.WidthScale = NumberSequence.new(1, 0)
			tr.FaceCamera = true
			tr.Enabled = false
			tr.Parent = b
			table.insert(self.Trails[paw], tr)
		end
	end
	-- traits de vitesse (Sprint) : emetteur continu sur le bassin
	local sl = Config.VFX.SpeedLines
	local pelvis = self.Bones.Pelvis
	if pelvis then
		local e = makeEmitter("SpeedLines", sl, pelvis)
		e.Texture = SPARK_TEX
		e.Rate = sl.rate
		e.EmissionDirection = Enum.NormalId.Back
		e.Size = NumberSequence.new(sl.size[1] * 4)
		e.Squash = NumberSequence.new(-2.5) -- particules etirees en traits
		e.Orientation = Enum.ParticleOrientation.VelocityParallel
		self.SpeedLines = e
	end
	-- poudre de whey : seulement pendant l'apparition (GingerSpawn la montre puis l'efface)
	self.Powder = model:FindFirstChild("Powder", true)
	if self.Powder and self.Powder:IsA("BasePart") then
		self.Powder.Transparency = 1
	end
	-- hauteur de repos de chaque os de patte (le pivot de Paw est au poignet / jarret, pas au sol)
	self.RestY = {}
	for _, paw in { "Paw_FL", "Paw_FR", "Paw_BL", "Paw_BR" } do
		local bone = self.Bones[paw]
		if bone then
			self.RestY[paw] = bone.WorldPosition.Y - model:GetPivot().Position.Y
		end
	end
	return self
end

function VFX:Handle(effect: string, at: string)
	if effect == "ClawTrailOn" or effect == "ClawTrailOff" then
		local paw = ATTACH[at] and ATTACH[at][1]
		for _, tr in (paw and self.Trails[paw]) or {} do
			tr.Enabled = effect == "ClawTrailOn"
		end
		return
	end
	local spec = Config.VFX[effect]
	if not spec then
		return
	end
	local bones = ATTACH[at] or {}
	for _, boneName in bones do
		local e = self.Emitters[effect] and self.Emitters[effect][boneName]
		if e then
			e:Emit(math.max(1, math.floor((spec.count or 1) / #bones)))
		end
	end
end

-- A appeler chaque frame par le jeu : etat de locomotion + appuis de pattes (hauteur des Paw).
function VFX:Update(locomotion: string)
	if self.SpeedLines then
		self.SpeedLines.Enabled = locomotion == "Sprint"
	end
	local running = locomotion == "Run" or locomotion == "Sprint"
	for _, paw in { "Paw_FL", "Paw_FR", "Paw_BL", "Paw_BR" } do
		local b = self.Bones[paw]
		local e = self.Emitters.RunDust and self.Emitters.RunDust[paw]
		if b and e then
			local low = (b.WorldPosition.Y - self.Model:GetPivot().Position.Y) < (self.RestY[paw] or 0.15) + 0.04
			if running and low and not b:GetAttribute("Planted") then
				e:Emit(if locomotion == "Sprint" then 3 else 2)
			end
			b:SetAttribute("Planted", low)
		end
	end
end

VFX.MakeEmitter = makeEmitter -- reutilise par GingerSpawn pour les effets du pot

return VFX
