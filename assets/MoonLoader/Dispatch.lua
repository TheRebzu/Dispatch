-- Dispatch, optional companion script. Shows the menu and writes small local state files.
-- No network, no chat commands, no chat contents, no input forwarding.
script_name("Dispatch")
script_version("3.0")
local folder

local function publish(name, ...)
    local file = io.open(folder .. name, "wb")
    if not file then return false end
    file:write(...)
    file:close()
    return true
end

-- Chat and dialog state
local typing=false
local function chatState()
    if type(isSampfuncsLoaded)=="function" and isSampfuncsLoaded()
        and type(isSampAvailable)=="function" and isSampAvailable()
        and type(sampIsChatInputActive)=="function" and type(sampIsDialogActive)=="function" then
        if sampIsDialogActive() then return "dialog" end
        return sampIsChatInputActive() and "open" or "closed"
    end
    return typing and "typing" or "idle"
end

function onWindowMessage(msg,key)
    if msg==0x102 and key==47 then typing=true end
    if msg~=0x100 then return end
    if key==13 or key==27 then typing=false
    elseif (key==84 or key==117 or key==111) and not isKeyDown(17) and not isKeyDown(18) then typing=true end
end

local function watchChat()
    local previous, last
    while true do
        wait(30)
        local ok,value=pcall(chatState)
        if not ok then value=typing and "typing" or "idle" end
        local now=os.time()
        if previous~=value or last~=now then
            if publish("chat", "C1|",tostring(now),"|",value,"|\n") then previous,last=value,now end
        end
    end
end

-- Weapon in hand
local function equipped()
    if not isPlayerPlaying(PLAYER_HANDLE) or not doesCharExist(PLAYER_PED)
        or isCharDead(PLAYER_PED) then return -1, "player" end
    local id = getCurrentCharWeapon(PLAYER_PED)
    if isPauseMenuActive() then return id, "pause" end
    if isCharInAnyCar(PLAYER_PED) then return id, "vehicle" end
    if type(isSampfuncsLoaded) == "function" and isSampfuncsLoaded()
        and type(sampIsChatInputActive) == "function" and isSampAvailable() then
        if sampIsChatInputActive() or sampIsDialogActive() then return id, "chat" end
    elseif typing then return id, "typing" end
    return id, "ok"
end

local function watchWeapon()
    local previous, last, lastError
    while true do
        wait(150)
        local ok, id, reason = pcall(equipped)
        if not ok or type(id) ~= "number" then
            if lastError ~= tostring(id) then print("Weapon read: " .. tostring(id)) end
            lastError = tostring(id)
            id, reason = -1, "error"
        end
        local now = os.time()
        local state = tostring(id) .. "|" .. reason
        if previous ~= state or last ~= now then
            if publish("weapon", "W2|", tostring(now), "|", state, "|\n") then previous,last = state,now end
        end
    end
end

-- Current district
local function currentZone()
    if not isPlayerPlaying(PLAYER_HANDLE) or not doesCharExist(PLAYER_PED)
        or isCharDead(PLAYER_PED) or getActiveInterior() ~= 0 then return "" end
    local x,y,z = getCharCoordinates(PLAYER_PED)
    if not z or z > 800 or z < -120 or (x == 0 and y == 0) then return "" end
    local key = getNameOfZone(x,y,z)
    if not key or key == "" then return "" end
    local name = getGxtText(key)
    if not name or name == key or #name > 60 or name:find("[%c%[%]{}|/]") then return "" end
    if name == "San Andreas" or name == "Unknown" or name == "NULL" then return "" end
    return name
end

local function watchZone()
    local previous = nil
    local last = 0
    while true do
        wait(350)
        local ok,zone = pcall(currentZone)
        if not ok then zone = "" end
        local now = os.time()
        if previous ~= zone or (zone ~= "" and now ~= last) then
            if publish("zone", "LS1|", tostring(now), "|", zone, "|\n") then previous,last = zone,now end
        end
    end
end

-- Single target in front of the camera
local previous, palette = nil, {}
local function colours()
    local f=io.open(getGameDirectory().."\\data\\carcols.dat","r")
    if not f then return end
    for line in f:lines() do
        if line:match("^%s*end%s*$") then break end
        local r,g,b,i=line:match("^%s*(%d+)%s*,%s*(%d+)%s*,%s*(%d+)%s*#%s*(%d+)")
        if i then
            r,g,b=tonumber(r),tonumber(g),tonumber(b)
            local hi,lo=math.max(r,g,b),math.min(r,g,b)
            local c
            if hi<45 then c="noir"
            elseif hi-lo<28 then c=lo>195 and "blanc" or "gris"
            elseif hi==r then
                if b>g+18 then c="rose"
                elseif g>r*0.72 then c="jaune"
                elseif g>r*0.46 and g>b*1.35 then c=r<160 and "marron" or "orange"
                else c="rouge" end
            elseif hi==g then c="vert"
            else c=r>g+18 and "violet" or "bleu" end
            palette[tonumber(i)]=c
        end
    end
    f:close()
end

local function observe()
    if not isPlayerPlaying(PLAYER_HANDLE) or not doesCharExist(PLAYER_PED) or isCharDead(PLAYER_PED)
        or isPauseMenuActive() or getActiveInterior()~=0 then return nil end
    local px,py,pz=getCharCoordinates(PLAYER_PED)
    local cx,cy,cz=getActiveCameraCoordinates()
    local w,h=getScreenResolution()
    local own=isCharInAnyCar(PLAYER_PED) and storeCarCharIsInNoSave(PLAYER_PED) or -1
    local one
    local function consider(kind,id,x,y,z,limit)
        local d=(x-px)^2+(y-py)^2+(z-pz)^2
        if d>limit^2 or d<1 then return true end
        local u,v=convert3DCoordsToScreen(x,y,z)
        if not u or not v or math.abs(u/w-0.5)>0.105 or math.abs(v/h-0.5)>0.21 then return true end
        if not isLineOfSightClear(cx,cy,cz,x,y,z,true,false,false,true,false) then return true end
        if one then return false end
        one={kind=kind,id=id,x=x,y=y,t=getGameTimer()}
        return true
    end
    for _,car in ipairs(getAllVehicles()) do
        if car~=own and doesVehicleExist(car) and isCarOnScreen(car) then
            local x,y,z=getCarCoordinates(car)
            if not consider("V",car,x,y,z+0.35,55) then return nil end
        end
    end
    for _,ped in ipairs(getAllChars()) do
        if ped~=PLAYER_PED and doesCharExist(ped) and not isCharDead(ped) and
           not isCharInAnyCar(ped) and isCharOnScreen(ped) then
            local x,y,z=getCharCoordinates(ped)
            if not consider("P",ped,x,y,z+0.4,22) then return nil end
        end
    end
    return one
end

local function sample()
    local a,b=previous,observe()
    previous=b
    if not a or not b or a.kind~=b.kind or a.id~=b.id or b.t<=a.t or b.t-a.t>900 then return "" end
    local dx,dy=b.x-a.x,b.y-a.y
    local speed=math.sqrt(dx*dx+dy*dy)*1000/(b.t-a.t)
    local dir=""
    if speed>1.3 and speed<95 then
        dir=({"nord","nord-est","est","sud-est","sud","sud-ouest","ouest","nord-ouest"})[1+math.floor(math.atan2(dx,dy)*4/math.pi+0.5)%8]
    end
    local text
    if b.kind=="V" then
        local model=getCarModel(b.id)
        if model<400 or model>611 then return "" end
        local key=getNameOfVehicleModel(model)
        local name=getGxtText(key)
        if not name or name=="" or name=="NULL" or #name>43 or name:find("[%c%[%]{}|/]") then return "" end
        local colour=palette[getCarColours(b.id)]
        text=name..(colour and " "..colour or "")
    else
        text=speed>3 and speed<14 and "personne en course" or "personne a pied"
    end
    return b.kind.."|"..text.."|"..dir
end

local function watchTarget()
    colours()
    local last,stamp,warning
    while true do
        wait(350)
        local ok,value=pcall(sample)
        if not ok then
            if warning~=tostring(value) then print("Visuel: "..tostring(value)) warning=tostring(value) end
            previous=nil
            value=""
        end
        local now=os.time()
        if value~=last or (value~="" and now~=stamp) then
            if publish("visuel", "LV1|",tostring(now),"|",value,"|\n") then last,stamp=value,now end
        end
    end
end

-- Menu
local function readPanel(path)
    local f = io.open(path, "rb")
    if not f then return end
    local stamp = tonumber(f:read("*l"))
    local lines = {}
    if stamp and math.abs(os.time()-stamp)<=1 then
        for i=1,12 do
            local line = f:read("*l")
            if not line then break end
            lines[i] = line:sub(1,185)
        end
    end
    f:close()
    if #lines==10 or #lines==12 then return lines end
end
local regular, bold, title, small
local white, mint, muted, amber = 0xFFF2F6FB,0xFF62DEC5,0xFFA0B5CB,0xFFF9CA7F
-- 848x446 layout, reduced and moved to the right side.
local S = 0.78
local function draw(panel)
    local w,h = getScreenResolution()
    local x,y = math.max(0,math.floor(w-848*S-16)), math.max(0,math.floor((h-446*S)/2))
    local room=math.min(w/S,848)
    local function px(v) return math.floor(v*S+0.5) end
    local function size(font,t) return renderGetFontDrawTextLength(font,t,true)/S end
    local function box(left,top,width,height,color)
        renderDrawBox(x+px(left),y+px(top),math.max(1,px(math.min(width,room-left))),math.max(1,px(height)),color)
    end
    local function label(font,text,left,top,color,width)
        local limit=math.min(width or 810,room-left-12)
        if limit<10 or not text then return end
        local function length(t) return size(font,t) end
        if length(text)>limit then
            local a,b=0,#text
            while a<b do
                local mid=math.ceil((a+b)/2)
                if length(text:sub(1,mid).."...")<=limit then a=mid else b=mid-1 end
            end
            text=text:sub(1,a).."..."
        end
        renderFontDrawText(font,text,x+px(left),y+px(top),color,true)
    end
    local list,guide=panel[11]=="list",panel[11]=="guide"
    box(0,0,848,446,0xF6101A27)
    box(0,0,5,72,mint)
    label(bold,guide and "GUIDE" or "Dispatch",21,15,mint)
    label(title,panel[1],104,10,white,room-128)
    label(regular,panel[2],21,43,muted)
    box(18,71,810,1,0xFF304359)
    for i=3,8 do
        local line,top=panel[i],79+(i-3)*36
        local active=line:sub(1,1)==">"
        if active then box(12,top,room-24,35,0xFF224154) box(12,top,3,35,mint) end
        if list and line:sub(2,2):match("%d") then
            box(24,top+6,25,23,active and mint or 0xFF304359)
            label(bold,line:sub(2,2),32,top+8,active and 0xFF111A27 or white)
            label(small,line:sub(5,15),63,top+10,mint,102)
            label(active and bold or regular,line:sub(16),170,top+8,white,room-196)
        elseif panel[11]=="form" and #line>=20 then
            label(small,line:sub(3,20),25,top+10,mint,172)
            label(regular,line:sub(21),204,top+8,white,room-227)
        else
            local caption=guide and i%2==1
            label(caption and bold or regular,line:gsub("^>"," "),23,top+8,caption and mint or white)
        end
    end
    box(1,301,room-2,102,0xFF192637)
    label(bold,panel[9],21,307,mint)
    if list or panel[11]=="form" then
        local msg=panel[12] or ""
        local n=#msg
        while n>0 and size(regular,msg:sub(1,n))>room-48 do n=n-1 end
        if n<#msg then n=msg:sub(1,n):match("^.*()%s") or n end
        label(regular,msg:sub(1,n),21,330,white)
        label(regular,msg:sub(n+1),21,350,white)
    end
    label(regular,panel[10],21,(list or panel[11]=="form") and 376 or 342,amber)
    label(small,guide and "Fleches   Changer de page      H   Retour" or
        list and "C Radio  N Notes  R Rapport  X Suggestions  I Fiche  J Scene  M Equipement  H Guide  P Profil  K Reglages  Pg Etape" or
        "Fleches   Naviguer     Entree   Valider     Echap   Retour",21,416,muted)
end

local function showMenu()
    regular = renderCreateFont("Segoe UI", 10, 0, 0)
    bold = renderCreateFont("Segoe UI", 10, 1, 0)
    title = renderCreateFont("Segoe UI", 12, 1, 0)
    small = renderCreateFont("Segoe UI", 8, 1, 0)
    if not (regular and bold and title and small) then return end
    local last, panel, tick
    while true do
        wait(0)
        local now = os.time()
        local t = getGameTimer()
        if not tick or t < tick or t-tick>=70 then
            tick = t
            panel = readPanel(folder .. "panel")
        end
        if panel and not isPauseMenuActive() then
            local ok,err=pcall(draw,panel)
            if not ok then print("Menu: "..tostring(err)) return end
        end
        if last~=now then
            publish("ready", tostring(now))
            last = now
        end
    end
end

function main()
    folder = getGameDirectory() .. "\\moonloader\\Dispatch\\"
    if not doesDirectoryExist(folder) then createDirectory(folder) end
    for _,job in ipairs({watchChat, watchWeapon, watchZone, watchTarget, showMenu}) do lua_thread.create(job) end
    wait(-1)
end
