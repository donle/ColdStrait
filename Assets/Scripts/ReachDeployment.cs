using System;
using UnityEngine;

namespace Strait
{
    public sealed partial class Skirmish
    {
        // Both camps exist before placing any mobile formation. Keep the
        // chosen resource corridor and both bridge exits clear at tick zero.
        bool[] deploymentArea;
        void DeployReach(){
            var terrain=layout.terrain;
            for(int side=0;side<2;side++){
                int site=terrain.Drop(plan,side);
                var hq=headquarters[side]=Spawn(Kind.Bastion,side,layout.Base(side));
                hq.deposit=side;
                if(plan.Build)continue;
                Spawn(Kind.Smelter,side,terrain.Lot(site,0)).deposit=side;
                Spawn(Kind.Foundry,side,terrain.Lot(site,2));
                Spawn(Kind.Barracks,side,terrain.Lot(site,3));
                Spawn(Kind.Dynamo,side,terrain.Lot(site,4));
                if(plan.Force(side)==Opening.Industry)funds[side]+=600;
            }
            grid.Update(units);
            deploymentArea=grid.Mainland();
            if(!plan.Build){grid.Departure(0);grid.Departure(1);}
            for(int side=0;side<2;side++){
                var start=layout.Base(side);
                var vein=layout.ore[side];
                int address=terrain.Drop(plan,side);
                var refinery=terrain.Lot(address,0);
                var facing=(vein-refinery).normalized;
                for(int n=0;n<(plan.Force(side)==Opening.Industry?2:1);n++){
                    Vector2 stand=refinery+facing*6.1f+Right(facing)*(n==0?-1.95f:1.95f);
                    var mule=Spawn(Kind.Mule,side,grid.Spawn(stand));
                    mule.deposit=side;mule.heading=mule.aim=mule.oldHeading=mule.oldAim=Yaw(facing);
                }
                if(plan.Build)continue;
                Vector2 towards=(layout.Base(1-side)-start).normalized;
                int bank=grid.Shore(start)|8;
                if(plan.Sea)grid.DeploymentDistances(start);
                int wings=plan.Defence?2:plan.extraGroups+1;
                Occupancy(side,null);
                Array.Clear(unavailable,0,unavailable.Length);
                // Alternate whole wings on the flanks. Within each wing,
                // reserve the lead vehicles before tucking infantry in behind.
                float yaw=Yaw(towards);
                var right=Right(towards);
                for(int w=0;w<wings;w++){
                    float x=wings==1?0:(w%2==0?-1:1)*10.3f;
                    float z=17.6f-(w/2)*11.4f;
                    var centre=start+towards*z+right*x;
                    for(int j=0;j<10;j++){
                        Kind kind;
                        if(j>=5)kind=j==5||j==8?Kind.Grenadier:Kind.Rifle;
                        else if(plan.Force(side)==Opening.Armour)kind=j==0?Kind.Kite:Kind.Lancer;
                        else if(plan.Force(side)==Opening.Recon)kind=j==2?Kind.Lancer:Kind.Kite;
                        else{
                            if(plan.Force(side)==Opening.Industry&&w==0&&(j==0||j==3))continue;
                            kind=j==0||j==4?Kind.Kite:j==2&&w%3==2?Kind.Volley:Kind.Lancer;
                        }
                        var aim=centre+right*((j%5-2)*(j>=5?2.36f:3.91f))-towards*(j>=5?4.44f:0);
                        var at=Berth(aim,kind,towards,false,bank,home:plan.Sea?start:null);
                        var unit=Spawn(kind,side,at);
                        unit.heading=unit.aim=unit.oldHeading=unit.oldAim=yaw;
                        Reserve(at,kind,towards);
                    }
                }
            }
            deploymentArea=null;
            if(plan.Sea)grid.EndDeployment();
        }
    }
}
