local millennium = require("millennium")
local utils = require("utils")
local lastCheck = {}
local function valid(id)
 return id == "335300" or id == "374320"
end
---@ffi
---@param id string
---@return string
function cloudStatus(id)
 if not valid(id) then return "idle" end
 local f=io.open(utils.getenv("LOCALAPPDATA").."\\SoulsCloud\\"..id.."\\status.txt","r")
 if not f then return "idle" end
 local r=f:read("*a")
 f:close()
 if r == "pending" and os.time() - (lastCheck[id] or 0) >= 30 then
  lastCheck[id] = os.time()
  utils.exec('start "" /b "%LOCALAPPDATA%\\SoulsCloud\\SoulsCloud.exe" '..id..' confirm')
 end
 return r
end
---@ffi
---@param id string
---@return string
function showHistory(id)
 if valid(id) then
  utils.exec('start "" "%LOCALAPPDATA%\\SoulsCloud\\SoulsCloud.exe" '..id..' restore')
 end
 return "done"
end
return {
 on_load=function() millennium.ready() end,
 on_unload=function() end,
 on_frontend_loaded=function() end,
 patches={{
  file=[[chunk~[0-9a-f]+\.js]],
  find=[[function LJn\(e\)\{return!e\.details\.bCloudEnabledForApp]],
  transforms={{
   match=[[function LJn\(e\)\{return!e\.details\.bCloudEnabledForApp]],
   replace=[[function LJn(e){if((e.details.unAppID===335300||e.details.unAppID===374320)&&#{{self}}?.Souls?.Status)return (0,Y.jsx)(#{{self}}.Souls.Status,{id:String(e.details.unAppID),Row:sW,Icon:ka,iconClass:dKn,styleName:U(zU,BU,DKn)});return!e.details.bCloudEnabledForApp]]
  }}
 }}
}
