#mode:overhead #music:1 #loop:yes
Hey, you there! #speaker: Warden #audio:animal_crossing_low
-> main

=== main ===
- Me? #speaker: Ranger
-Yes, you. Have you seen a suspicious looking woman? #speaker: Warden
-I'm not sure, what's in it for me? #speaker: Ranger
-Honor?... You do know #speaker: Warden
-I can throw you in jail for obstructing the law, right?
-Uhhh #speaker: Ranger
#mode:screen
What will you do?#layout:empty #audio:animal_crossing_mid
    + Knockout warden #show: 1 #hide:0
        #mode: overhead
        holy shit #speaker: Ranger #audio:animal_crossing_low
            ++Bribe
                Hmm, don't mind if I do I guess. Thank you, weird little man. #speaker: Ranger #position:0 #position: 1,2 
                #mode:screen #layout:empty #audio:animal_crossing_mid
                        You turn a corner and quickly hide in the alleyway between a bakery and a pub. #hide:2 #hide:3
                            +++ Enter bakery
                            There's only one person in the bakery besides the owner.
                            #transition:Level5 #stop:1
                            -> END
                            +++ Enter pub
                            You find a group of drunk soldiers crying inside.
                            #transition:Level4#stop:1
                            -> END

            ++Intimidate
                What did I do to you? Okay I get it chill bro. #speaker: Ranger #mode: overhead #position:1,2 #audio:animal_crossing_low
                
                        Across the alleyway you can see a bakery and a pub. #mode:screen #layout: empty #hide:2 #hide:3 #audio:animal_crossing_mid
                            +++ Enter bakery
                            There's only one person in the bakery besides the owner.
                            #transition:Level5 #stop:1
                            -> END
                            +++ Enter pub
                            You find a group of drunk soldiers crying inside.
                            #transition:Level4 #stop:1 
                            -> END
    
    + Run away#hide:2 #hide:3 #position: 2 #audio:animal_crossing_mid
        Across the alleyway you can see a bakery and a pub.
        ++ Enter bakery
            There's only one person in the bakery besides the owner.
            #transition:Level5 #stop:1
            -> END
        ++ Enter pub
            You find a group of drunk soldiers crying inside.
            #transition:Level4 #stop:1
            -> END
            
