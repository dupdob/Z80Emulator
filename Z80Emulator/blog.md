# Writing a Z80 Emulator in C#, the pilot

# Rationale
## Why another emulator?
Let's get this straight: I will not pretend this project has any value beyond an educational one.
Many very good emulator already exists, so nobody asked for one more. Plus, choosing a virtual machine based language
relying on garbage collection for memory management is a weird choice, to put it kindly.
So why I decided to start this project? The project objective here is to write a **faithful** 
ZX Spectrum emulator; it will not be my first one. I have already written one in 68K assembler on an
Atari ST 30 years ago, but it never worked properly for some reason. I was able to get it to boot, 
but was never able to get through the first interactive command. Some bug I was never able to find and fix.
So there may be a bit of frustration behind this project; but I also find this very fun.

### Why now?
I think I am a better programmer than I was 30 years ago, plus computer performance has improved by like
5 orders of magnitude, making it easier to achieve a great result. For reference, the Atari ST was maybe
6-10 times faster than a ZX Spectrum, so achievieng acceptable performance was tricky.

### Why posting about this?
I started documenting the project so I could have a journal for it. And I needed a place to keep
required information and needed links. While writing down these notes I though others may be interested:
- those wondering what it means to write an emulator
- those how live the Z80 and/or Sinclair computers
- those who finds interest in neat trick
- those who are interested in hardware architecture, especially old ones.

Personally, I suspect my main driver are the last ones here. I find old hardware fascinating due
to the engineering tricks they used. And replicating them in software is cute.

Well these are my more or less valid reasons for going through this. I hope some of you will find
it funny at least, interesting would be better.

## Why C#?
I have been using C# for years, so I am comfortable with it. I expect to achieve decent performances, and the resulting
code may be universal; I am bit worried on how to emulate some hardware features, such as keyboard entry or graphics.
But it should be fun.

Next post will cover the basic of the Z80 architecture.

----

# Writing a Z80 Emulator in C#, episode 1

## Introduction
The Z80 microprocessor, developed by Zilog in the 1970s, is a
popular 8-bit CPU used in many classic computers and gaming consoles. 
Writing an emulator for the Z80 can be a rewarding experience, allowing you to understand low-level programming and 
computer architecture. In this blog post, I'll walk you through the process of creating a simple Z80 emulator in C#. 

I want to have an emulation that is as truthful as possible, ideally ensuring perfect timing and behavior.

## Overall design
I think that the software architecture of the emulator should mirror the architecture of the Z80 itself. As such, 
it is important to understand the architecture of the Z80; by the way, I use 'How to program the Z80' by Rodnay Zaks as 
a reference book.

Here is a view of the macro architecture of the Z80:

![Z80 macro architecture.png](Z80%20macro%20architecture.png)
## High Level components
Using previous diagram, I can identify the following high level components:
- **CPU**: The CPU is the core of the Z80, responsible for executing instructions, managing registers, and controlling 
the overall operation of the microprocessor.
- **Buses**: Buses are simple components, but like the clock, they need to be carefully designed to support extensible
  emulation and correct timing.
- **Memory**: The memory component represents the addressable memory space of the Z80, which includes RAM and ROM, which
probably will probably require two separate classes. As a reminder, The Z80 can address up to 64KB of memory out of the
box and more thanks to bank switching.
- **I/O Ports**: The I/O ports component handles communication with external devices, such as keyboards, displays, 
and other peripherals. This part needs to be expandable to support various types of devices.
- **Clock**: The clock component generates the timing signals that synchronize the operation of the Z80. The Z80 
operates at various clock speeds, typically ranging from 2.5 MHz to 8 Mhz. It should be carefully designed to ensure
good timing accuracy.

Note that most of these components are hosted in an integrated circuit (IC), except for the clock, which was
usually a discrete component in those days.
### CPU
This is the core of our architecture. We will discuss it in further posts.

### Buses
There are three buses in a Z80 based architecture:
The **address bus** is used by the CPU to select an address. As it is 16 bits wide, it means that 65536 (64K) memory
positions can be selected. The address bus is also used for I/O operations. Dedicated lines on the control bus
are used to specify when the bus contains a valid address and its destination (memory or I/O).

The **data bus** is used to transmit data between the CPU and the other components (memory or I/O).
Lines on the control bus are used to specify if the memory is to be read from an external components (by the CPU) or if 
the Z80 is pushing data to an external components (write).

The **control bus** aggregates several lines used for control and orchestration of the various components. Some have
been described above:
- RD & WR: which signals either read or write access to the memory 
- IORQ & MREQ: which discriminates between memory and I/O requests 

We can also mention:
- 'RESET' line which is used to request a reset of the processor.
- 'WAIT' line which tells the CPU to wait for the memory to answer
- 'BUSRQ' line telling another component request to use the address and data buses

Emulating these lines is important for accurate system emulation. That being said, we can disregard
them for the first steps.

### Clock
The clock component is a key component of the Z80 emulator. It must be designed to be accurate and efficient:
we don't want to waste CPU cycles in the host machine just to emulate the clock of the Z80.
On one hand of the spectrum, we can have a very accurate clock, triggering 4M times per second ensuring perfect timing,
but it will probably require dedicating a whole CPU core to the emulator. On the other hand of the spectrum, we can 
have an OK clock, that ensures 400K ticks happens every tenth of seconds. It will be far more efficient, but far less 
accurate: it is likely these 400k ticks will be executed in far less than 1/10th of a second. Plus, cross components
synchronization will have a very low resolution.

It is hard to choose, so the best approach is not to choose between those two extremes, but design a flexible system
that can do both.

### RAM/ROM
RAM stands for random access memory, ROM for read only memory (still randomly accessible). Those are pretty easy to
emulate. Basic implementation simply requires protecting ROMs from being written to, but a more complete emulation
requires handling bus contention situation when memory is used by more than one component, such as for
video memory.

### PIO
PIO means 'Programmable Input/Output'. This is an important part, as a computer without any I/O capability wil be
pretty pointless. While it is not mandatory for the first steps, we will eventually need some I/Os to interact with the
system we will be emulating. The only thing we should keep in mind is that each I/O kind is controlled via dedicated
circuitry, as such our architecture should support multiple subcomponents.  

In the next post, I will focus on the beating heart of this architecture: the **clock**.

### Appendices
Reference [Programming the Z80 (R.Zaks)](https://archive.org/details/Programming_The_Z80_Third_Edition_Rodnay_Zaks)

----

# Writing a Z80 Emulator in C#, episode 2

## Tic Toc, here comes the clock
If I want my emulator to be faithful, it requires a proper clock. Indeed, everything in a computer
is orchestrated by a clock. And while current computers have several of them nowadays, the first home computers
relied on a single clock, with careful considerations on how to orchestrate the various integrated circuit
present on the motherboard.

## Heart of crystal
The clock of a computer is built around a [crystal oscillator](https://en.wikipedia.org/wiki/Crystal_oscillator) that
is a responsible for providing a regular pulse. As said in previous post, this oscillator acts as the conductor for all
components.

![A 4Mhz crystal](crystal.png) _A 4Mhz crystal_

While it is the simplest component that we have to emulate, this is no trivial task either. The problem is that it is
also the fastest; the first Z80 used a 2.5 Mhz, but latest versions were able to reach 20Mhz.

Modern CPUs speed is typically a few Ghz, a thousand times faster than the Z80. Nonetheless, the code must be compact and
efficient. If written carelessly, we may end with a slow emulated machine, or even a slow host machine.

## Rationale
Why bother emulating a clock, you may ask? just write the emulator, it will be fast enough. 
Well, not so fast, if you pardon my lame pun.
One important thing to bear in mind is that home computer speed was a constant. Then a computer model was sold with the
exact same speed for many years: the ZX Spectrum stayed at 3.5Mhz from 1982 up to 1992, when it was discontinued.
Therefore, programs, especially games, relied on this fixed speed and are unusable if running on faster hardware.

## Make if works, make it clean, make it slow approach
The easiest way to address this problem is to use screen refresh as a synchronization point: if you ensure
1/50th (or 1/60th for NTSC) of the cycles happens every 1/50th (resp. 1/60th) of a second, everything will be in sync
with display speed. This approach even allows to make speed adjustable: increasing performance of the emulated hardware
is just a matter of changing how many cycles happens every frame. If you allow 1/25th of the cycles in 1/50th of a
second, you have doubled the speed of the emulated platform.

## Limitations
Alas, this approach has more or less serious consequences, depending on the hardware you are emulating. For example
the ZX Spectrum relied on the Z80 to generated (crude) sound waves. Result would be catastrophic based on previously
described approach, since wave generation will happen in bursts every 1/50th of a second; meaning you either do not
support sound, or try to somehow detects what sound the code is trying to generate to emulate it properly.
The ZX 81 is even trickier, as its CPU is directly involved in generating the **VIDEO SIGNAL**. You can 
replicate the default behaviour, which is text based. But some software replaced this default behaviour in order
to have finer graphic display and this will be next to impossible to replicate.

## A better approach
The ideal approach is to have a clock that raises an event every simulated clock tick. This obviously requires a very 
efficient implementation. Here is the approach I used:
1. Use a high resolution timer
2. Limit calculations to a minimum
3. Busy wait for the next tick to limit latency drift

For (1), I use the 'Stopwatch' class, which is based on a high resolution timer if available. Note that it relies on the
RDTSC instruction, which is not reliable when CPU frequency scaling is used on some older Intel CPU.
But it is the best we can do in C#, so we will use it.
Using a dedicated thread allows to busy wait without impacting the rest of the system; thus (3) is covered.
For (2), the first step is to realize we are actually interested in the ratio between the emulated frequency and our 
reference frequency (Stopwatch's here); hence we can simplify this ratio by dividing both values by their GCD.
### CGI to the rescue
In practice, the Stopwatch frequency is often 1Ghz, and the Z80 frequency is 3.5Mhz, so the ratio is 200/7, as in,
we need to trigger 7 emulated ticks every 200 ticks of the Stopwatch. Of course, the resulting ratio is not an integer,
so we turn then to the [Bresenham algorithm](https://en.wikipedia.org/wiki/Bresenham%27s_line_algorithm) which is based
on integer arithmetic. One may be surprised to see a graphics algorithm used here, but it provides an elegant solution
when one has to handle ratios with a cumulated error. It allows the code to be simultaneously efficient and accurate.

Here the main loop of the clock thread, demonstrating the Bresenham algorithm:!çà
```csharp
// generate regular pulses aligned to the desired frequency
private void Pulsar()
{
    Ticks = 0;
    var lastTick = 0L;
    var cumulated = 0L;
    _stopwatch.Start();
    var cancellationToken = _cts.Token;
    // note: _normalizedEmulatedFrequency and _normalizedInternalFrequency are
    // respectively the emulated frequency and the internal frequency divided by their GCD
    while (!cancellationToken.IsCancellationRequested)
    {
        var current = _stopwatch.ElapsedTicks;
        // cumulate the elapsed time, scaled to the emulated frequency
        cumulated += (current - lastTick)*_normalizedEmulatedFrequency;
        // if we reached the threshold, emulated tick(s) have passed
        while (cumulated>_normalizedInternalFrequency)
        {
            cumulated -= _normalizedInternalFrequency;
            lock (_lock)
            {
                Ticks ++;
                Monitor.Pulse(_lock);
            }
        }
        // keep track of last internal tick
        lastTick = current;
    }
}
```
I achieve 7-8 Mhz emulation on my 2020 MacBook Pro, which is far enough for a ZX Spectrum. This code still works at
10Mhz and above, but a single loop takes too much time, and the delay slowly builds up.
Note that it can reach higher emulation speed by batching notifications, but it will lose the timing accuracy; also, 
the algorithm works best if the internal frequency is above the emulated frequency.

## Stuff gets edgy


Next post will cover the buses.

----

### References
- [Programming the Z80 (R.Zaks)](https://archive.org/details/Programming_The_Z80_Third_Edition_Rodnay_Zaks)
- [Timing in Mame macro architecture](https://aarongiles.com/old/mamemem/part6.html)

----


### Appendices
Useful sources

- [Programming the Z80 (R.Zaks)](https://archive.org/details/Programming_The_Z80_Third_Edition_Rodnay_Zaks)
- [Timing in Mame macro architecture](https://aarongiles.com/old/mamemem/part6.html)
- [I/O on comp.sys.sinclair FAQ](https://worldofspectrum.org/faq/reference/ports.htm)
