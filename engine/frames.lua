-- SPDX-License-Identifier: GPL-2.0-or-later
-- Only sampled pixels cross IPC. The thumbnail worker scales frames before readback.
local hex = {}
for i=0,255 do hex[i]=string.format("%02x",i) end
local pending
local function send(kind,id,w,h)
    local f=mp.command_native({"screenshot-raw","video","bgr0"})
    if not f or not f.data then mp.commandv("script-message","luma-miss",id);return end
    if kind=="thumb" then
        w=math.min(f.w,288)
        h=math.min(320,math.max(1,math.floor(w*f.h/f.w+0.5)))
        if h==320 then w=math.max(1,math.floor(h*f.w/f.h+0.5)) end
    end
    local pixels={}
    for y=0,h-1 do
        local row=math.floor((y+.5)*f.h/h)*f.stride
        for x=0,w-1 do
            local offset=1+row+4*math.floor((x+.5)*f.w/w)
            local b,g,r=string.byte(f.data,offset,offset+2)
            pixels[#pixels+1]=hex[b]..hex[g]..hex[r]
        end
    end
    mp.commandv("script-message","luma-"..kind,id,tostring(w),tostring(h),table.concat(pixels))
end
mp.register_script_message("luma-sample",function(id) send("palette",id,48,27) end)
mp.register_script_message("luma-seek",function(id,sec)
    pending=id
    mp.commandv("seek",sec,"absolute+exact")
end)
mp.register_event("playback-restart",function()
    if pending then local id=pending;pending=nil;send("thumb",id) end
end)
