--!nonstrict
-- GingerSpawn : apparition de GINGER sur la map.
-- Le pot de whey (WheyPot.glb) tremble, le couvercle saute, Ginger jaillit avec de la poudre sur lui,
-- atterrit et se secoue : la poudre s'envole et retombe au sol (PowderFlakes), puis le pot disparait.
-- Usage :
--   local anim = GingerAnimator.new(model); local vfx = GingerVFX.new(model)
--   anim.OnVFX.Event:Connect(function(e, at) vfx:Handle(e, at) end)
--   GingerSpawn.Play(model, ReplicatedStorage.WheyPot, anim, vfx)
local TweenService = game:GetService("TweenService")
local Config = require(script.Parent.GingerConfig)
local GingerVFX = require(script.Parent.GingerVFX)

local GingerSpawn = {}

local POT_RIM_HEIGHT = 2.96 -- studs (bord du pot, pot a l'echelle 1,3)
local POT_RADIUS = 1.46

local function tweenTransparency(parts: { BasePart }, target: number, duration: number)
	for _, p in parts do
		TweenService:Create(p, TweenInfo.new(duration, Enum.EasingStyle.Quad, Enum.EasingDirection.Out), {
			Transparency = target,
		}):Play()
	end
end

function GingerSpawn.Play(ginger: Model, potTemplate: Model, anim, vfx): Model
	local spec = Config.Spawn
	-- 1. pot pose derriere Ginger (Ginger regarde -Z : derriere = +Z)
	local pot = potTemplate:Clone()
	pot:PivotTo(ginger:GetPivot() * CFrame.new(spec.PotOffset))
	pot.Parent = ginger.Parent
	local ctrl = pot:FindFirstChildOfClass("AnimationController") or Instance.new("AnimationController")
	ctrl.Parent = pot
	local animator = ctrl:FindFirstChildOfClass("Animator") or Instance.new("Animator")
	animator.Parent = ctrl
	local a = Instance.new("Animation")
	a.AnimationId = spec.PotAnimationId
	local potTrack = (animator :: any):LoadAnimation(a)
	potTrack.Looped = false
	potTrack.Priority = Enum.AnimationPriority.Action4

	-- 2. effets du pot : nuage de poudre au bord, poussiere au pied
	local body = pot:FindFirstChild("PotBody", true)
	local pivot = pot:GetPivot()
	local rim = Instance.new("Attachment")
	rim.Name = "PotRim"
	rim.Parent = body
	rim.WorldPosition = (pivot * CFrame.new(0, POT_RIM_HEIGHT, 0)).Position
	local base = Instance.new("Attachment")
	base.Name = "PotBase"
	base.Parent = body
	base.WorldPosition = (pivot * CFrame.new(0, 0.05, -POT_RADIUS * 0.8)).Position
	local burst = GingerVFX.MakeEmitter("WheyBurst", Config.VFX.WheyBurst, rim)
	local dust = GingerVFX.MakeEmitter("PotDust", Config.VFX.PotDust, base)
	local conn = anim.OnVFX.Event:Connect(function(effect: string, at: string)
		if at == "pot_rim" then
			burst:Emit(Config.VFX.WheyBurst.count)
		elseif at == "pot_base" then
			dust:Emit(Config.VFX.PotDust.count)
		end
	end)

	-- 3. poudre sur Ginger : visible, puis disparait pendant qu'il se secoue
	local powder = ginger:FindFirstChild("Powder", true)
	if powder and powder:IsA("BasePart") then
		powder.Transparency = 0
		task.delay(spec.PowderFade[1], function()
			tweenTransparency({ powder }, 1, spec.PowderFade[2] - spec.PowderFade[1])
		end)
	end

	-- 4. les deux animations demarrent ensemble
	anim:Play("Spawn")
	potTrack:Play(0)

	-- 5. fin : le pot reste sur sa derniere image (sinon les os reviennent au repos : couvercle sur le pot),
	--    le pot disparait, la poudre tombee au sol reste encore GroundPowderTime secondes
	task.delay(math.max(0, spec.Length - 0.05), function()
		potTrack:AdjustSpeed(0)
	end)
	task.delay(spec.Length, function()
		conn:Disconnect()
		local potParts, groundParts = {}, {}
		for _, d in pot:GetDescendants() do
			if d:IsA("BasePart") then
				table.insert(d.Name == "PowderFlakes" and groundParts or potParts, d)
			end
		end
		tweenTransparency(potParts, 1, spec.PotFadeOut)
		task.delay(spec.GroundPowderTime, function()
			tweenTransparency(groundParts, 1, 1.0)
			task.delay(1.1, function()
				pot:Destroy()
			end)
		end)
	end)
	return pot
end

return GingerSpawn
