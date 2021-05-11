
local service_rom = {
	roms = {
        ["super mario kart"] = "Super Mario Kart (USA).sfc",
        ["street fighter 2"] = "Super Street Fighter II (Europe).sfc",
        ["chrono trigger"] = "Chrono Trigger (USA).sfc",
        ["tetris attack"] = "Tetris Attack (USA) (En,Ja).sfc",
    }
}

function service_rom.rom_file_name(matchId)
	
    return service_rom.roms[matchId]
	
end

return service_rom
