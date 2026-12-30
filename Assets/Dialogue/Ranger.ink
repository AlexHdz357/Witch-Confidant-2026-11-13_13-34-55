#mode:overhead
Hey, you there! #speaker: Warden
-> main

=== main ===
- Me? #speaker: Ranger
-Yes, you. Have you seen a suspicious looking woman on your way here? #speaker: Warden
-I'm not sure, what's in it for me? #speaker: Ranger
-Honor?... You do know I can throw you in jail for obstructing the law, right? #speaker: Warden
-Uhhh #speaker: Ranger
#layout:empty
What will you do?
    + Knockout warden
        You knockout the warden out cold #hide:0 #show:1
            ++Bribe the ranger?
                #mode:overhead
                Hmm, don't mind if I do I guess. Thank you, weird little man. #speaker: Ranger #position:0 #position: 1,2 
                #layout:empty
                        You turn a corner and quickly hide in the alleyway between a bakery and a pub. #hide:2 #hide:3
                            +++ Enter bakery
                            There's only one person in the bakery besides the owner.
                            #transition:Level4
                            -> END
                            +++ Enter pub
                            You find a group of drunk soldiers crying inside.
                            #transition:Level5
                            -> END

            ++Intimidate the ranger?
                #mode: overhead
                What did I do to you? Okay I get it chill bro. #speaker: Ranger #position:1,2
                #layout: empty 
                        You turn a corner and quickly hide in the alleyway between a bakery and a pub. #hide:2 #hide:3
                            +++ Enter bakery
                            There's only one person in the bakery besides the owner.
                            #transition:Level4
                            -> END
                            +++ Enter pub
                            You find a group of drunk soldiers crying inside.
                            #transition:Level5
                            -> END
    
    + Run away from warden#hide:2 #hide:3 #position: 2
        You turn a corner and quickly hide in the alleyway between a bakery and a pub.
        ++ Enter bakery
            There's only one person in the bakery besides the owner.
            #transition:Level4
            -> END
        ++ Enter pub
            You find a group of drunk soldiers crying inside.
            #transition:Level5
            -> END
            
