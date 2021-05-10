
local service_rom = {
	roms = {
        ["street fighter 2"] = "Super Street Fighter II (Europe).sfc",
        ["chrono trigger"] = "Chrono Trigger (USA).sfc"
    }
}

function service_rom.rom_file_name(matchId)
	
    return service_rom.roms[matchId]
	
end

return service_rom
