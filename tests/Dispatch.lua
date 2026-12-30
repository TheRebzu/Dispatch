-- Run from the repository root under LuaJIT, without opening the game.
script_name=function()end
script_version=function()end
function yes()return true end
function no()return false end
PLAYER_PED=1
PLAYER_HANDLE=0
isPlayerPlaying=yes
doesCharExist=yes
isCharDead=no
isPauseMenuActive=no
getActiveInterior=function()return 0 end
getCharCoordinates=function(id)return 0,id==1 and 0 or 10,0 end
getActiveCameraCoordinates=function()return 0,0,2 end
getScreenResolution=function()return 1600,900 end
isCharInAnyCar=function(id)return id==1 end
storeCarCharIsInNoSave=function()return 10 end
doesVehicleExist=yes
isCarOnScreen=yes
isCharOnScreen=yes
isLineOfSightClear=yes
local cars,people,t={10,11},{1},0
getAllVehicles=function()return cars end
getAllChars=function()return people end
getCarCoordinates=function()return 0,10+t/100,0 end
convert3DCoordsToScreen=function()return 800,450 end
getGameTimer=function()return t end
getCarModel=function()return 560 end
getNameOfVehicleModel=function()return "SULTAN" end
getGxtText=function()return "Sultan" end
getCarColours=function()return 3,1 end
local function run(sample,palette)
    palette[3]="rouge"
    local function step()t=t+350 return sample() end
    assert(step()=="")
    assert(step()=="V|Sultan rouge|nord")
    cars={10,11,12}
    assert(step()=="")
    cars={10}
    assert(step()=="")
    people={1,2}
    assert(step()=="")
    assert(step()=="P|personne a pied|")
    isLineOfSightClear=no
    assert(step()=="")
    print("OK LuaJIT: model, colour, direction, own vehicle, ambiguity, pedestrian, occlusion")
end
local file=assert(io.open("assets/MoonLoader/Dispatch.lua","rb"))
local code=file:read("*a")
file:close()
run(assert(loadstring(code.."\nreturn sample,palette"))())

-- Whole script : one thread per job, each state file written in the Dispatch folder.
local written,jobs,created={},{},nil
local panel=os.time().."\nRenfort\n1L12\n> 1  RADIO      texte\n 2\n 3\n 4\n 5\n 6\nEntree\nConseil\nlist\napercu"
local open,drawn=io.open,0
io.open=function(path,mode)
    local name=path:match("^G:\\moonloader\\Dispatch\\(%a+)$")
    if not name then return nil end
    if mode=="rb" then
        local rest=panel
        return {read=function() local line,after=rest:match("^([^\n]*)\n?(.*)$") rest=after return line~="" and line or nil end,close=yes}
    end
    return {write=function(_,...) written[name]=table.concat({...}) end,close=yes}
end
getGameDirectory=function()return "G:" end
doesDirectoryExist=no
createDirectory=function(path)created=path end
isCharInAnyCar=no
getCurrentCharWeapon=function()return 24 end
getNameOfZone=function()return "IWD" end
getGxtText=function()return "Idlewood" end
getCharCoordinates=function()return 10,10,10 end
renderCreateFont=function()return {} end
renderGetFontDrawTextLength=function(_,text)return #text*7 end
renderDrawBox=function()drawn=drawn+1 end
renderFontDrawText=function()drawn=drawn+1 end
isKeyDown=no
lua_thread={create=function(job)jobs[#jobs+1]=coroutine.create(job)end}
wait=function()coroutine.yield()end
assert(loadstring(code))()
local start=coroutine.create(main)
assert(coroutine.resume(start))
for _=1,4 do
    t=t+350
    for _,job in ipairs(jobs) do local ok,err=coroutine.resume(job) assert(ok,err) assert(coroutine.status(job)=="suspended") end
end
io.open=open
assert(#jobs==5 and created=="G:\\moonloader\\Dispatch\\" and drawn>0)
assert(written.weapon:match("^W2|%d+|24|ok|\n$"),written.weapon)
assert(written.chat:match("^C1|%d+|idle|\n$"),written.chat)
assert(written.zone:match("^LS1|%d+|Idlewood|\n$"),written.zone)
assert(written.visuel:match("^LV1|"),written.visuel)
assert(written.ready:match("^%d+$"),written.ready)
print("OK LuaJIT: Dispatch.lua, five jobs, state files, menu drawn")
