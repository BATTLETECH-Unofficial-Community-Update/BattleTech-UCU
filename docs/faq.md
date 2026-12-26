---
title: BTUCU FAQ
permalink: /faq/
---
# Frequently asked questions

1. [Does BT-UCU support Linux/MacOS?](#linux-macos)
2. [Does BT-UCU support GOG?](#gog)
3. [Do you support BTAU / BTA Light, BEX:T, RogueTech, or (insert modpack here)?](#modpacks)
4. [How does multiplayer work?](#multiplayer)
5. [Do Steam achievements still work?](#achievements)
6. [What is the status of the famous memory leak?](#memory-leak)
7. [Do you have Paradox's permission to create and distribute the UCU?](#permission)
8. [Is your work open source? How can we tell what's actually being installed? What's that about being good Internet citizens?!?](#open-source)
9. [What is the significance of the 'community' mantle in BTUCU, given that this project was started by one guy?](#community)

## 1. Does BT-UCU support Linux/MacOS? {#linux-macos}

BTUCU supports Apple silicon (arm64) Macs and Linux. On Linux, you can use either the Windows install through Proton or the native Linux version with Vulkan shaders.

## 2. Does BT-UCU support GOG? {#gog}

Yes. Credit to @LiA1H4 for gifting a GOG key to the project. Cloud sync and achievements should work. Cross-platform multiplayer (GOG ↔ Steam) also works.

## 3. Do you support BTAU / BTA Light, BEX:T, RogueTech, or (insert modpack here)? {#modpacks}

BTUCU supports BTAU, BTA Light, BEX:T, Hyades Rim, and xAI. RogueTech is incompatible with BTUCU because its launcher only recognizes the retail Battletech.exe. RogueTech compatibility is possible as a technical matter in the event the RogueTech team desires it.

It is the goal of BT-UCU to support mods that work with retail without requiring those mods to make accommodations for BT-UCU. BT-UCU does not edit mods on disk, but adds adapters to support interoperability that redirect what the mods expect from Unity 2018 to work with Unity 7, and also to accommodate multiplayer.

## 4. How does multiplayer work? {#multiplayer}

A host may 'form a party' from the boot screen and any guests that join will 'come along' to any campaign or career the host loads. MP works via LAN, direct connect, or Steam lobbies. Guests are assigned permissions by the host for whether or not they are allowed to use the mechlab, the starmap, engineering, barracks, time control, event decisions, or 'nothing' which means 'available to be assigned a mech in lance setup.' After contracts are accepted, the lance setup screen includes a UI element to assign one or more mechs to each player. Players who are not assigned mechs will be observers.

## 5. Do Steam achievements still work? {#achievements}

Yes. UCU uses Steam just like retail Battletech does.

## 6. What is the status of the famous memory leak? {#memory-leak}

There were several sources of memory leaks in the retail release and in some of the mods used by the big modpacks. The largest leak was due to a problem with the Mono runtime used by Unity 2018 (and also by Unity 6). Since UCU is now based on Unity 7 and does not use mono, that memory leak is gone. UCU also patches all of the remaining retail sources of memory leaks.

## 7. Do you have Paradox's permission to create and distribute the UCU? {#permission}

We contacted PDX before releasing BTUCU and were told that, provided we aren't charging money or allowing people to play the game who don't own the game, our project fell under their User Generated Content policy. Please note that this is not the same thing as PDX approving our project. They did not review our release and bless us. They simply pointed to their already-quite-generous UGC policy. We are grateful for that policy and do not wish to supply any reason for them to make it less generous. That is why we require a full retail install: we distribute the 'user generated' portion (the bits we replace or override). We do not distribute the base game and you cannot take BT-UCU and magic it into the retail release even if you were to decompile the installer data. Even so, we have several layers of 'do you own this product' that are a bit of a nuisance but which are meant to dedicate our commitment to respecting Paradox Interactive's intellectual property and being good Internet citizens.

## 8. Is your work open source? How can we tell what's actually being installed? What's that about being good Internet citizens?!? {#open-source}

We publish source for the following components:

1. The BT-UCU installer (along with a validated manifest that shows what, exactly, the installer is doing)
2. Adapters BT-UCU employs to make various mods compatible with Unity 7 and/or multiplayer
3. Anything that is our own code which does not reference or modify HBS code.
4. The BT-UCU MapKit, along with all BT-UCU shaders

The one core component of BT-UCU that we do not publish is the series of patches we apply to the retail game to bring it forward to Unity 7. The reason for this is that a patch contains the 'diffs' between the outcome we want (the patched version) and the base version, and the base version is HBS' proprietary code and is not ours to publish. There was no way for us to represent with integrity to Paradox that we would be good stewards of this project while also publishing their source, much less behaving as though it were ours to license. The BTUCU team consulted an attorney regarding the above and has chosen to follow the legal advice we received.

The choice was therefore to publish the project in the manner we have, or not do it at all, in which case: someone else would have. If anything changes and PDX indicates that they don't care about our publishing patches (since they are just snippets of code) then we will be happy to open up the entire project to the maximum extent permitted.

## 9. What is the significance of the 'community' mantle in BTUCU, given that this project was started by one guy? {#community}

Three components:

1. Baked into the mission of UCU is our commitment to supporting the modpacks that have defined the BT mod scene for many years. This was not mandatory; we could have released UCU and left it up to the modpacks. It is a lot of work to take an engine built for Unity 7 and CoreCLR and ensure that mods written for Unity 2018 and Mono continue to work in it. But that feeds into...
2. We want you to play the game that you want the way that you want to play it. You should not be able to divine what the UCU team thinks about VTOLs or some tabletop rule or the other by installing UCU. You should simply be able to enjoy whatever mods you already use more efficiently.
3. We are committed to accepting and responding to feedback from the community. As of late December 2026, we have closed more than 150 issues (bugs, feature requests) reported to us -- typically within 24 hours of their creation.

Finally, although UCU began in one room with a target audience of one child, it now has a development team spanning three continents. We all play and enjoy Battletech and we hope that the things we want are representative of an uncontroversial view of what many in the community want. If you feel differently, we encourage constructive criticism!
