
# AI Disclosures

![AI involvement: Code only. Art assets, creative writing, music and audio, and video are not marked.](docs/ai-involvement.svg)

AI was used in the review and evaluation of the retail version of Battletech and in the creation of the patches that form the foundation of the BTUCU update. This document addresses how we use AI (and how we do not use AI) and the systems in place to assure quality and prevent 'slop.'

BTUCU was founded by a veteran software developer and its development team has four such veterans, as of the publication of this policy. Our livelihoods rely on getting AI usage 'right' and leaving code in better condition than we found it. We have all been through some version of a journey that included curiosity, followed by alienation from AI slop, followed by education, and ending in a place where we have varying degrees of comfort with the tools we use in our jobs and to manage the BTUCU project.

Because BTUCU is fundamentally a game engine update and not a content mod, we are able to measure the quality of what we produce through automated testing and the below count of bugs shipped. We do not have to address questions concerning AI usage in art, sprites, 3D models, animations, music, or narrative writing. We approach those things the way we expect most people do: with skepticism, whether because we are artists ourselves in some capacity or simply because we prefer an organic component to such things. But the BTUCU Core release does not contain any of those things, with the exception of a couple of small SVG icons, so those questions are properly left to content mod authors and the community.

ONE EXCEPTION: We used AI to make the little stick figure guy in the launcher throwing the bucket of paint on a mech and we aren't sorry.

## Our Commitment to Quality and Bugfixes

We believe that users should expect a stable experience that does not crash or break their saves. We appreciate that you are entrusting your recreational time to our project and we believe that you should expect the same quality and consistency from BTUCU that you expect from a retail product.

All of our [reported issues](https://issues.btucu.org) get addressed in short order (often less than 24 hours) and the majority of them concern our two biggest jobs: multiplayer co-op and mod compatibility.  Most of the items you see in our release notes are 'adapters' UCU adds to support existing mods in multiplayer, or else an optimization to the game engine. Genuine regressions (areas where we introduce a crash or significant bug that didn't exist in a previous release) are rare, but we track them below as one of the barometers for our code quality.

'Missing requirements' is far more common: this refers to an issue discovered when a player used a mod that we hadn't tested, either at all or with multiplayer. These issues still get fixes, but they're not 'as bad' as regressions because they reflect the fact that there are hundreds of mods in the BT community and that we don't have the resources to test every version of every mod with multiplayer.

![Bugs We Shipped: regressions and missing requirements, by the release each arrived in, with retail's and mods' own bugs counted apart.](docs/bugs-shipped.svg?v=20261211)

## Our Contribution to the Community

We are developing a document that outlines the tools that we use to build and maintain BTUCU so that we can elevate the 'floor' for AI usage. Nobody wants slop: we don't want to build it and you don't want to use it. 

## AI in Creative Content Using BTUCU

While BTUCU itself is not open source simply because it contains retail code that is not ours to license, we do not place restrictions on content that is built 'for' UCU. If your mod requires changes to the Battletech engine, you are welcome to stop by [our Discord](https://discord.gg/EwjeK3WWdG) and discuss it, or [submit a proposal](https://issues.btucu.org) for what you would like added or changed. 

We offer the following guidelines for AI usage in content created for use with BTUCU, but they are guidelines only that come from our experience talking the issues to death and from our own experience in creative endeavors. You do you.

* **Narrative Prose**: Limit AI usage to spelling, grammar, and localization. AI context windows are great for programming but not great for a winding narrative thread, and besides, people can 'just tell.' There are plenty of creative people in the BT community who would be happy to help you with prose.
* **Game Portraits/Sprites**: We think that [MegaMek had a very sensible approach](https://megamek.org/2026/01/18/Addressing-AI-Tools-in-MegaMek-Development.html) to the issue of portrait generation. 
* **2D Art/3D Models and Music**: This is (to us) the biggest open question going into 2027. We believe that, while it is possible to use AI in conjunction with organic sources (e.g. start with a sketch or person-made art) to get where you want to go, it is very, very easy to fall into a trap where your audience looks at what you've made and 'can just tell' that it isn't right. We're not experts on art or 3D modeling or rigging, so on this subject we're just People On the Internet With Opinions. It seems plausible that an avenue exists that enables mod authors who have some of the relevant expertise (for example, a 2D artist) to translate their work into the game where it requires 3D modeling skills that they don't have. We look forward to how this question plays out.
* **Maps/Level Design**: We haven't seen this one come up yet but we expect to, so we're reserving judgment, but we expect that, as with many things, there is a middle path that balances quality with human oversight and review.
* **Sound Effects**: Sound FX engineers used to punch hanging slabs of meat to get the right effect. It's OK if you don't have hanging slabs of meat around. Does it sound good? That's probably fine.