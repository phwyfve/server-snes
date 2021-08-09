
local service_rom = {
	roms = {
        ["earthworm jim"] = "Earthworm Jim (USA).sfc",
        ["super street fighter II"] = "Super Street Fighter II (Europe).sfc",
        ["earthbound"] = "Earthbound (U) [f1].smc",
        ["tetris attack"] = "Tetris Attack (USA) (En,Ja).sfc",
    }
}

function service_rom.rom_file_name(matchId)
	
    return service_rom.roms[matchId]
	
end

return service_rom
