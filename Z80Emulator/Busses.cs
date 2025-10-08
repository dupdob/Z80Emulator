namespace Z80Emulator;


// this class represent the system busses
public class Busses
{
    /// <summary>
    /// Gets or sets the address on the bus (16 bits).
    /// </summary>
    public ushort Address { get; set; }
    /// <summary>
    /// Gets or sets the data on the bus (8 bits).
    /// </summary>
    public byte Data { get; set; }
    
}