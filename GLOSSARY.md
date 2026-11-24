# Glossary

**Angler**
A person who uses the app. Every Trip belongs to exactly one Angler: the one who started it. Every Angler can browse every other Angler and their Trips; there is no relationship between Anglers.
_Avoid_: user, fisher, member, friend

**Trip**
One fishing outing by one Angler, from the moment it is started until it is finished. A Trip is either active or finished; an Angler logs Catches only on an active Trip. Anglers fishing together each start their own Trip.
_Avoid_: session, outing, shared trip

**Spot name**
The optional, free-text name an Angler gives a place: where a Trip starts (typed when starting it) and, separately, where a Catch was made (typed when logging it). Not chosen from a list, and separate from the location (the captured coordinates).
_Avoid_: spot list, venue, location (that is the coordinates)

**Catch**
A fish an Angler logs during one of their active Trips. A Catch always belongs to exactly one Trip and records its own location, because Anglers move around during a Trip. It names one Species, and may carry a length, a weight and a note.
_Avoid_: fish, entry, log

**Species**
The kind of fish a Catch is, chosen from a fixed list rather than typed freely: Salmon, Perch, Pike, Rainbow trout, Sea trout, Brown trout, Grayling. There is no "Other".
_Avoid_: fish type, breed

**Conditions**
The weather at a specific place and moment (temperature, wind and sky), captured automatically rather than typed in by the Angler: once where a Trip is started, and again where each Catch is logged. They may arrive a moment after the Trip or Catch they belong to, or be unavailable.
_Avoid_: weather report, forecast

**Feed**
The shared, chronological stream of Trip and Catch activity that every Angler can see: Trips started, Catches logged and Trips finished, shown as they happen.
_Avoid_: timeline, news, wall
