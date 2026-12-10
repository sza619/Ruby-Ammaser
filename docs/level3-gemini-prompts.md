# Level 3 "Frozen Cavern": art to make with Gemini

**Theme:** an ice cave in dark blues and teal. Red rubies and the green goblin stand out against it, and it looks
nothing like level 1 (purple night) or level 2 (lava). To use another theme, change the words in **bold** in the prompts.

The player, rubies, fake rubies, hearts and flags are reused, so you don't need to make those.

## How to do it
1. Open Gemini and pick image generation.
2. Start a chat and **attach `cactus.png` and `staticplatformbig.png`** from `Assets/characters/` as style examples.
3. Paste the **style prompt** below, then the asset prompts **one at a time in the same chat**, so everything matches.
4. Make 2 or 3 versions of each and keep the best one. Fix small things by asking, for example
   "same image, but make the outline thicker".
5. Download at full size, name the file as shown, and put it in `C:\Users\szaaa\Work\MyWork\ruby-kit\level3-raw\`.
   Not in `Assets/`: the raw files need cleaning first.

Don't worry about exact sizes or removing the background. Gemini often draws a fake checkerboard when asked for
transparency, so the prompts ask for a solid **pink (#FF00FF)** background instead. Claude removes it, crops, resizes and
imports the pictures.

## Style prompt (paste first)
> I'm making sprites for a 2D side-scrolling platformer. Use the attached images as the style reference: simple
> hand-drawn digital art, flat colours with one darker shade, thick uneven black outlines, slightly wobbly lines, like a
> drawing made with a round brush. No gradients, no realistic textures, no 3D look, no text, no watermark, no drop
> shadows. Theme: **a frozen ice cavern, dark navy, teal and pale ice blue**. Never use red, green or pink in the
> drawings: red is for the rubies and green is for the player. I'll ask for one image at a time. Reply "ready".

## Must have (9 images)

**1. `bg-3.png`: background** (attach `bg-2.png` too)
> Draw a wide game background, 4:3 landscape: the inside of **a huge frozen cavern, with dark navy rock walls, pale blue
> icicles hanging from the top and a glowing teal frozen lake in the middle distance**. Same brush style as the attached
> lava background. Large simple shapes, quite dark and low contrast so that characters in front stand out. Keep the bottom
> quarter almost plain dark navy. No characters, no platforms, no pink background. Fill the whole image.

**2. `ice_platform_long.png`: the ground**
> Draw one long ground platform seen exactly from the side, 16:9 image. **A flat snow-covered top, with dark blue ice and
> rock below**. It must run from the left edge of the image to the right edge with no ends visible, the same height all the
> way, and the left edge must line up with the right edge so it can repeat. The top must be a straight horizontal line. Solid
> flat #FF00FF background above and below.

**3. `ice_platform_small.png`: stepping stone**
> Draw one short floating platform from the side in the same style as the long one, about as wide as it is tall, flat
> straight top, **broken ice underneath**, both ends visible. Centred on a solid flat #FF00FF background.

**4. `ice_moving.png`: moving platform (safe)**
> Draw one floating moving platform from the side, about 4 times wider than tall: **wooden planks tied with rope, with a
> little snow on top**. Flat straight top. It must look clearly different from the ice ground. Centred on a solid flat
> #FF00FF background.

**5. `ice_deadly.png`: moving platform that hurts**
> Draw the same size of floating platform, but obviously dangerous: **sharp ice spikes all along the top and bottom, dark
> metal in the middle, with bright yellow warning stripes**. Centred on a solid flat #FF00FF background.

**6. `ice_crystal.png`: obstacle that replaces the cactus** (some will secretly hide a ruby)
> Draw one standing obstacle from the side, about twice as tall as wide: **a cluster of sharp pale blue ice crystals growing
> up from the ground**. Flat at the bottom so it can stand on a floor. Centred on a solid flat #FF00FF background.

**7. `ice_bat.png`: enemy that flies left and right**
> Draw one enemy from the side, facing right: **a chubby ice bat with pale blue wings spread wide and grumpy yellow eyes**.
> Funny rather than scary. The whole body visible. Centred on a solid flat #FF00FF background.

**8. `ice_spider.png`: enemy that goes up and down on a thread**
> Draw one enemy from the front, hanging upside down: **a dark blue frost spider with white markings and yellow eyes, legs
> spread**. No thread or web in the picture. Centred on a solid flat #FF00FF background.

**9. `ice_door.png`: exit door**
> Draw one exit door from the front, taller than wide: **an old wooden door in a thick ice arch, with a warm yellow light
> shining around its edges**. Flat at the bottom. Centred on a solid flat #FF00FF background.

## Nice to have
**10. `icicle.png`: a new trap that falls when you walk under it** (level 3's own surprise; needs new code)
> Draw one single hanging icicle from the side, about 3 times taller than wide, flat at the top and very sharp at the
> bottom, **pale ice blue**. Centred on a solid flat #FF00FF background.

**11. `ice_bat_2.png`: second bat frame, so its wings flap** (send right after picture 7)
> The same bat, same size, position and colours, but with the wings pointing down.

**12. `ice_hills.png`: hills between the background and the level**
> Draw a wide strip of **jagged ice rock shapes**, all in one very dark navy colour, 21:9 image. The shapes rise from the
> bottom and fill less than half the height. The left edge must line up with the right edge so it can repeat. Solid flat
> #FF00FF background above the shapes.

## Check each picture before saving it
- The pink background is one flat colour, with no pink on the drawing itself.
- The outline is thick and dark all the way round, and nothing is cut off at the image edge (except 1, 2 and 12).
- Tops of platforms are straight and level.
- The bat faces **right**.
- There is no text and no red or green.
- It isn't a known character from another game or film. Ask for a different design if it looks like one.

Sizes for drawing by hand instead are in [level3-assets.md](level3-assets.md).
