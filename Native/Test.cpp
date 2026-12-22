#define SIMULATE
#include "Core.h"
#include "ReleasePolicy.h"
#include <cassert>
#include <iostream>
int main(){
 assert(releaseResult(true,false,true,true)==2);
 assert(releaseResult(true,true,true,true)==0&&releaseResult(true,false,false,true)==0);
 assert(releaseResult(false,false,false,true)==3&&releaseResult(false,false,false,false)==1);
 int calls=0;auto yes=[&](){calls++;return true;};
 assert(!verifyQuiet(false,yes,yes)&&calls==0);
 assert(!verifyQuiet(true,[](){return false;},yes)&&calls==0);
 assert(!verifyQuiet(true,yes,[&](){return ++calls==2;})&&calls==3);
 assert(verifyQuiet(true,yes,yes)&&calls==6);
 std::cout<<"PASS ownership classification and stop verification including stale second sample\n";
 Options o{2,5,100,90,50,40,40,70,20,8,3};
 {
    Options current=o;current.layout=SeqLayout;current.reset=50;
    for(int depth:{20,86,100})for(int size:{5,40})for(int reset:{10,85}){
       Options requested=current;requested.depth=depth;requested.size=size;requested.reset=reset;requested.gain=44;
       int edge=std::min(seqReset(current),seqReset(requested));
       for(int sign:{-1,1})for(int delta:{0,1,10000}){
          Options step=requested;
          bool wait=deferStroke(step,current,32767+sign*(edge+delta));
          assert(wait==(delta>0)&&step.gain==44);
          assert(step.depth==(wait?current.depth:depth)&&step.size==(wait?current.size:size)&&step.reset==(wait?current.reset:reset));
       }
    }
    Options h=o;h.layout=13;Core test(h);
    h.channel=35;test.tune(h);assert(test.pattern.channelPercent==35);
    h.channel=38;test.tune(h);assert(test.pattern.channelPercent==38);
    std::cout<<"PASS live H band and sequential old/new common reset boundary in both directions\n";
 }
 // Only the portion of a seated rail target beyond physical travel can
 // borrow the otherwise idle neutral spring. Check both physical limits.
 for(int width:{80,95,100})for(int pos:{0,50,100})for(int col:{0,1,2,3})for(int dir:{-1,1}){
    if(col==3&&dir<0)continue;
    Options v=o;v.layout=13;v.width=width;v.position=pos;v.depth=100;v.channel=38;
    v.longitudinal=15;v.size=35;v.zone=39;v.shape=3;
    Core c(v);
    int x=std::lround(c.pattern.slotPositionAsJoystick(c.pattern.slot_list.at(2*col)));
    int sign=col==3?-1:1, t=0;
    auto step=[&](int delta,int depth){return c.tick(x+sign*delta,32767+dir*depth,100,0,20000,0,0,t+=5);};
    auto axis=[&](const char* name){return static_cast<DICONDITION*>(c.output.effects.at(name).params->lpvTypeSpecificParams)[0];};
    assert(!step(0,0));const auto home=axis("neutralSpring");
    int gear=step(0,31000);assert(gear);
    for(int delta:{0,100,2184,5000,14000,17000,2184}){
       if(x+sign*delta<0||x+sign*delta>65535)continue;
       assert(step(delta,31000)==gear);
       const auto rail=axis("slotSpring"), extra=axis("neutralSpring");
       long edge=std::clamp(rail.lOffset,-10000L,10000L);
       long dist=std::abs(joystickPositionToFFBOffset(x+sign*delta)-edge);
       if(edge==rail.lOffset||dist>=10000)assert(!extra.lPositiveCoefficient);
       if(extra.lPositiveCoefficient){
          assert(extra.lOffset==edge&&extra.lPositiveCoefficient==extra.lNegativeCoefficient);
          assert(extra.lPositiveCoefficient<=rail.lPositiveCoefficient);
          assert(dist*(rail.lPositiveCoefficient+extra.lPositiveCoefficient)<=100000000L);
       }
       if(width==100&&delta==2184)assert(extra.lPositiveCoefficient==((col==0||col==3)?10000:0));
       if(width==95&&pos==100&&col==0&&delta==5000)assert(extra.lPositiveCoefficient>0&&extra.lPositiveCoefficient<10000);
    }
    assert(!step(2184,0));
    assert(axis("neutralSpring").lOffset==home.lOffset&&axis("neutralSpring").lPositiveCoefficient==home.lPositiveCoefficient);
 }
 std::cout<<"PASS clipped rail assistance, bounded sum, unmodified inner rails and immediate neutral restoration\n";
 // Move across the channel while partially pulled towards second or fourth.
 for(int shape:{0,1,2,3})for(int dir:{-1,1})for(int side:{-1,1})
 for(int channel:{5,20,38,45})for(int strength:{0,15,30}){
    Options v=o;v.layout=13;v.depth=100;v.gain=100;v.channel=channel;v.shape=shape;
    v.longitudinal=strength;v.size=35;v.zone=39;
    Core c(v);
    auto y=[&](){return static_cast<DICONDITION*>(c.output.effects.at("slotSpring").params->lpvTypeSpecificParams)[1];};
    int t=0;
    auto step=[&](int x,int distance){t+=5;return c.tick(x,32767+dir*distance,100,0,20000,0,0,t);};
    int radius=32767*channel/100,home=c.homeX();
    int start=side<0?0:home;
    int gap=std::lround(c.pattern.getSlotSpacingAsJoystick());
    assert(!step(home,0)&&!step(start,0));
    for(int d:{radius*2/5,radius*4/5,radius}){
       assert(!step(start,d));auto ref=y();
       assert(ref.lOffset==0&&ref.lPositiveCoefficient<=strength*100);
       long prior=ref.lPositiveCoefficient;
       for(int pct=1;pct<=50;pct++){
          assert(!step(start+gap*pct/100,d));
          assert(y().lOffset==0&&y().lPositiveCoefficient>=prior&&y().lNegativeCoefficient==y().lPositiveCoefficient);
          if(pct<=29)assert(y().lPositiveCoefficient==ref.lPositiveCoefficient);
          prior=y().lPositiveCoefficient;
       }
       assert(prior==10000);
    }
    int divider=start+gap/2;
    for(int extra:{-2,-1,0,1,0,1,100,1000,18000,100}){
       assert(!step(divider,std::min(32767,radius+extra)));
       assert(y().lOffset==0&&y().lPositiveCoefficient==10000&&y().lNegativeCoefficient==10000);
       auto support=static_cast<DICONDITION*>(c.output.effects.at("detentSpring").params->lpvTypeSpecificParams);
       assert(!support->lOffset&&!support->lDeadBand&&support->lPositiveCoefficient==0&&support->lNegativeCoefficient==0);
       assert(support->dwPositiveSaturation==0&&support->dwNegativeSaturation==0);
    }
    assert(!step(divider,radius)&&y().lOffset==0&&y().lPositiveCoefficient==10000);
    assert(!step(home,0)&&!step(home,18000));
    assert(!y().lPositiveCoefficient&&step(home,30000)==(dir<0?3:4));
 }
 std::cout<<"PASS neutral sweeps, progressive divider resistance, return and 3/4 capture across 4 shapes, 4 widths and 3 Y settings\n";
 for(int depth=65;depth<=100;depth++)for(int dir:{-1,1}){
    Options v=o;v.layout=13;v.depth=depth;v.channel=30;v.size=35;v.shape=3;v.gain=100;
    Core c(v);int x=c.homeX();
    c.tick(x,32767,100,0,20000,0,1,0);
    int edge=(32767*depth+99)/100;
    int time=5;
    for(int dist:{edge, (edge+32767)/2,32767,edge}){
       assert(c.tick(x,32767+dir*dist,100,0,20000,0,1,time)==(dir<0?3:4));
       auto axes=static_cast<DICONDITION*>(c.output.effects.at("slotSpring").params->lpvTypeSpecificParams);
       assert(axes[1].lOffset==dir*depth*100&&axes[1].lPositiveCoefficient==10000&&axes[1].lNegativeCoefficient==10000);
       time+=5;
    }
    c.tick(x,32767+dir*(edge-10),100,0,20000,0,1,time);
    auto axes=static_cast<DICONDITION*>(c.output.effects.at("slotSpring").params->lpvTypeSpecificParams);
    assert(axes[1].lPositiveCoefficient==0&&axes[1].lNegativeCoefficient==0);
 }
 std::cout<<"PASS fixed stop through overtravel and return at 65-100 percent on both ends\n";
 {
    auto rail=[](Core& c){return static_cast<DICONDITION*>(c.output.effects.at("slotSpring").params->lpvTypeSpecificParams)[0];};
    for(int shape:{0,1,2,3})for(int width:{60,85,100})for(int position:{0,50,100}){
        Options v=o;v.layout=13;v.width=width;v.position=position;v.depth=100;v.shape=shape;v.channel=30;
        Core locked(v),open(v);v.layout=14;Core seven(v);
        auto& p=seven.pattern;
        const int edge=int(std::lround(p.slotPositionAsJoystick(p.slot_list[4])));
        const int far=int(std::lround(p.slotPositionAsJoystick(p.slot_list[6])));
        const int gap=far-edge;
        for(auto c:{&locked,&open,&seven})c->tick(edge,32767,100,0,20000,0,c!=&open);
        assert(locked.reverseLocked&&!open.reverseLocked&&!seven.reverseLocked);
        assert(p.hasSlotWall(SLOT_WALL_RIGHT));
        for(int percent=0;percent<=100;percent++){
            int x=edge+gap*percent/100;
            for(auto c:{&locked,&open,&seven})assert(!c->tick(x,32767,100,0,20000,0,c!=&open));
            auto a=rail(locked),b=rail(seven);
            assert(a.lOffset==b.lOffset&&a.lNegativeCoefficient==b.lNegativeCoefficient&&a.lPositiveCoefficient==b.lPositiveCoefficient);
        }
        for(int sign:{-1,1}){
            assert(seven.tick(far,32767+sign*31500,100,0,20000,0,1)==(sign==-1?7:-1));
            assert(!seven.reverseLocked&&!seven.reverseStatus);
            assert(!seven.tick(far,32767,100,0,20000,0,1));
        }
        for(int pct:{4,12,22,29}){
            int x=edge+gap*pct/100;
            for(auto c:{&locked,&open,&seven}){
                auto step=[&](int d){return c->tick(x,32767+d,100,0,20000,0,c!=&open);};
                assert(!step(0));auto mid=rail(*c);
                assert(mid.lPositiveCoefficient==10000);
                assert(step(-31000)==5);
                for(int sign:{1,-1}){
                    for(int d=-31000;d<=31000;d+=250){
                        int gear=step(sign*d);
                        if(d==31000)assert(gear==(sign>0?6:5));
                        auto a=rail(*c);
                        assert(a.lOffset==mid.lOffset&&a.lPositiveCoefficient==mid.lPositiveCoefficient&&a.lNegativeCoefficient==mid.lNegativeCoefficient);
                    }
                }
                assert(!step(0));
            }
        }
    }
    std::cout<<"PASS shared 6+R and 7+R neutral wall, all shapes, nine geometries, seventh and reverse with lock request ignored\n";
    std::cout<<"PASS 5-6-5 outer X rail continuity including locked and unlocked, four rightward offsets, 250-count steps\n";
 }
 {
    Options a=o;a.depth=100;a.channel=30;a.size=30;a.retention=100;
    auto spring=[](Core& c,const char* name){
        return static_cast<DICONDITION*>(c.output.effects.at(name).params->lpvTypeSpecificParams);
    };
    for(int layout:{0,1,2,3,12,13,14})for(int width:{60,100})for(int pos:{0,50,100})for(int bias:{-15,0,15}){
        a.layout=layout;a.width=width;a.position=pos;a.bias=bias;
        Core c(a);
        for(const auto& slot:c.pattern.slot_list)if(slot.number==3){
            double column=std::clamp(slot.position_pct_nominal+bias*.01,0.,1.);
            double home=(100-width)*pos*.0001+width*.01*column;
            assert(std::abs(c.homeX()-home*65535)<.51);
            c.tick(c.homeX(),32767,100,0,20000);
            assert(std::abs(spring(c,"neutralSpring")->lOffset-(home*20000-10000))<1.1);
        }
    }
    a.layout=0;a.width=100;a.position=50;a.bias=0;
    Core c(a);assert(c.homeX()==32768);
    a.layout=13;Core six(a);assert(six.homeX()==21845);
    std::cout<<"PASS guide and neutral X share third column, trim, clipping, width and alignment across 7 geometries\n";
    for(int sign:{-1,1}){
        auto lateral=[&](int pct){
            c.tick(32767,32767+sign*(32767*pct/100),100,0,20000);
            return spring(c,"neutralSpring")->lPositiveCoefficient;
        };
        assert(lateral(0)==4000&&lateral(30)==4000&&std::abs(lateral(50)-2000)<=1&&lateral(71)==0&&lateral(100)==0);
        lateral(0);
    }
    std::cout<<"PASS full lateral spring through neutral, half midway to detent and zero while seated\n";
    auto rail=[&](int shape,int x,int y){
        Options v=a;v.shape=shape;Core f(v);
        f.tick(x,32767,100,0,20000);
        f.tick(x,32767+y,100,0,20000);
        return spring(f,"slotSpring")->lPositiveCoefficient;
    };
    assert(rail(0,4100,11000)==10000);
    assert(rail(1,4100,11000)<rail(0,4100,11000)&&rail(2,4100,11000)<rail(0,4100,11000));
    assert(rail(1,17745,-11000)<rail(0,17745,-11000)&&rail(2,17745,-11000)<rail(0,17745,-11000));
    assert(rail(3,4100,11000)<rail(2,4100,11000));
    assert(rail(3,17745,-11000)<rail(2,17745,-11000));
    six.pattern.shape=3;
    assert(six.pattern.railScale(six.pattern.slot_list[1],{10922,43767,0,0})>.999);
    std::cout<<"PASS Angled Wide mirrors 2/3 relief and preserves divider\n";
    for(int shape:{1,2,3}){
        assert(rail(shape,4100,23000)==rail(0,4100,23000));
        assert(rail(shape,47790,11000)==rail(0,47790,11000));
        assert(rail(shape,61435,11000)==rail(0,61435,11000));
        assert(rail(shape,47790,7500)==rail(0,47790,7500));
    }
    std::cout<<"PASS 2 and 3 facing edges eased in both directions, deep rails and reverse wall preserved\n";
    // Exercise both ends of each cross-column shift, including a rightward
    // approach to fourth on 5->4. Keep the observed X spring at 45%.
    for(int layout:{0,13})for(int channel:{33,38})for(int shape:{0,2,3}){
        Options v=a;v.layout=layout;v.channel=channel;v.depth=v.width=100;
        v.centre=45;v.shape=shape;v.size=35;v.zone=36;v.detent=75;v.resistance=20;
        for(int lower:{2,4})for(int direction:{-1,1}){
            Core g(v);
            int from=direction>0?lower:lower+1, to=direction>0?lower+1:lower;
            auto pos=[&](int gear){return int(std::lround(g.pattern.slotPositionAsJoystick(g.pattern.slot_list.at(gear-1))));};
            int start=pos(from),end=pos(to);
            int dx=(end-start)/5;
            int lip=32767*channel/100+1000;
            auto step=[&](int x,int d){return g.tick(x,32767+direction*d,100,0,20000);};
            auto checkLip=[&](){
                long k=spring(g,"slotSpring")->lPositiveCoefficient;
                if(!shape)assert(k==10000);
                else if(shape==2)assert(k>3500&&k<3800);
                else assert(k>350&&k<590);
            };
            assert(!step(start,0));
            assert(step(start,31000)==from);
            assert(!step(start+dx,lip));checkLip();
            assert(!step((start+end)/2,0));
            assert(spring(g,"neutralSpring")->lPositiveCoefficient==4500);
            assert(!step(end-dx,-lip));checkLip();
            assert(step(end,-31000)==to);
            assert(spring(g,"slotSpring")->lPositiveCoefficient==10000);
        }
    }
    std::cout<<"PASS 5+R / 6+R 5->4, 4->5, 3->2, 2->3 paths: facing lips, 33/38 neutral, 45 X, deep capture\n";
    for(int layout:{0,1,2,3,12,13,14})for(int shape:{2,3}){
        Options v=a;v.layout=layout;v.shape=shape;Core g(v);
        auto& p=g.pattern;
        const int cols=int(p.slot_list.size()/2);
        for(int i=0;i<cols*2;i++)for(int dir:{-1,1}){
            const auto& slot=p.slot_list[i];int next=i/2+dir;
            int x=int(std::lround(p.slotPositionAsJoystick(slot)+dir*.2*p.getSlotSpacingAsJoystick()));
            int y=32767+(slot.isOrientationFwd()?-1:1)*11000;
            bool open=false;
            if(slot.number>0&&next>=0&&next<cols){
                for(int j:{2*next,2*next+1}){
                    int n=p.slot_list[j].number;
                    if(n>0&&(n==slot.number+1||n==slot.number-1))open=true;
                }
                if(p.hasSlotWall(SLOT_WALL_RIGHT)&&std::max(i/2,next)==cols-1)open=false;
            }
            assert((p.railScale(slot,{x,y,0,0})<1.)==open);
        }
    }
    std::cout<<"PASS all 7 H geometries: consecutive forward neighbours only, walls, reverse, blank and outside edges preserved\n";
    for(int layout:{0,1,2,3,12,13,14})for(int clutch:{0,100})for(int channel:{30,45}){
        a.layout=layout;a.channel=channel;a.shape=0;Core classic(a);
        a.shape=1;Core round(a);a.shape=2;Core angle(a);a.shape=3;Core wide(a);
        int time=0;
        for(const auto& slot:classic.pattern.slot_list){
            int x=int(classic.pattern.slotPositionAsJoystick(slot));
            for(int d=0;d<=200;d+=2){
                int y=32767+(slot.orientation?-1:1)*std::min(d,200-d)*32767/100;
                int xx=std::clamp(x+(d<70?1600:0),0,65535);
                time+=20;
                int key=classic.tick(xx,y,clutch,0,20000,100,0,time);
                for(auto p:{&round,&angle,&wide}){
                    assert(p->tick(xx,y,clutch,0,20000,100,0,time)==key);
                    assert(p->grinding==classic.grinding&&p->lockPercent==classic.lockPercent);
                    assert(spring(*p,"slotSpring")[1].lPositiveCoefficient==spring(classic,"slotSpring")[1].lPositiveCoefficient);
                }
            }
        }
    }
    std::cout<<"PASS matched gear, grind, retention and fore/aft coefficient traces for all shapes, layouts, clutch extremes, neutral 30 and 45\n";
    a.layout=0;a.depth=65;a.size=40;a.channel=35;assert(!acceptable(a));a.channel=34;assert(acceptable(a));
    a.bias=16;assert(!acceptable(a));a.bias=-15;a.shape=4;assert(!acceptable(a));
    std::cout<<"PASS native bounds for channel, trim and shape\n";
 }
 {
    for(int layout:{0,13})for(int shape:{0,1,2,3})for(int channel:{30,45})for(int dx:{-1500,0,1500}){
        Options v=o;v.layout=layout;v.shape=shape;v.channel=channel;v.depth=100;v.retention=100;
        Core g(v);int x=g.homeX()+dx;
        auto step=[&](int d){return g.tick(x,32767+d,100,0,20000);};
        assert(!step(0)&&step(-32000)==3);
        for(int sign:{1,-1}){
            int last=sign==1?3:4;
            int changes=0;
            for(int d=-32000;d<=32000;d+=1000){
                int key=step(d*sign);
                if(key!=last){++changes;assert(key==(changes==1?0:(sign==1?4:3)));last=key;}
                if(std::abs(d)<=32767*channel/100){
                    auto axis=static_cast<DICONDITION*>(g.output.effects.at("neutralSpring").params->lpvTypeSpecificParams);
                    assert(axis->lPositiveCoefficient==v.centre*100&&axis->lNegativeCoefficient==v.centre*100);
                }
            }
            assert(changes==2);
        }
    }
    std::cout<<"PASS direct 3-4-3 shifts, 5+R and 6+R, all shapes, neutral 30/45, X drift +/-1500, full X in neutral\n";
    for(int channel:{20,30,45})for(int zone:{10,30,40,41,45})for(int sign:{1,-1}){
        Options v=o;v.channel=channel;v.zone=zone;v.grind=100;v.depth=100;assert(acceptable(v));
        Core g(v);
        auto step=[&](int d){return g.tick(32767,32767+d*sign,0,0,20000);};
        int edge=32767*std::max(channel,zone)/100;
        assert(!step(0)&&!step(edge)&&!g.grinding&&g.manager.grinding()==GrindingState::OFF);
        assert(!step(edge+1)&&g.grinding);
        assert(!step(edge)&&!g.grinding&&g.manager.grinding()==GrindingState::OFF);
        assert(!step(0)&&!g.grinding);
    }
    Options invalid=o;invalid.zone=46;assert(!acceptable(invalid));
    std::cout<<"PASS grind onset and stop at wider of neutral and grind zone, including 45 percent both ways\n";
    Options six=o;six.layout=Core::SixR;six.depth=100;
    assert(std::string(AllPatterns.at(six.layout).name)=="6+R");
    for(int width:{60,85,100})for(int position:{0,50,100}){
       six.width=width;six.position=position;
       Core c(six);
       auto col=[&](int i){return int(std::lround(c.pattern.slotPositionAsJoystick(c.pattern.slot_list.at(i))));};
       int fourth=col(3),edge=col(4),r=col(7);
       auto sample=[&](int x,int y,int lock){return c.tick(x,y,100,0,20000,0,lock);};
       assert(!sample(fourth,32767,1)&&c.reverseLocked);
       assert(sample(fourth,65534,1)==4);
       assert(!sample(fourth,32767,1));
       Core ref(six);
       auto wall=[](Core& shifter){return static_cast<DICONDITION*>(shifter.output.effects.at("slotSpring").params->lpvTypeSpecificParams)[0];};
       assert(!ref.tick(fourth,32767,100,0,20000));
       for(int pct=0;pct<=100;pct++){
          const int x=edge+(r-edge)*pct/100;
          assert(!sample(x,32767,1));
          assert(!ref.tick(x,32767,100,0,20000));
          auto a=wall(c),b=wall(ref);
          assert(a.lOffset==b.lOffset&&a.lPositiveCoefficient==b.lPositiveCoefficient&&a.lNegativeCoefficient==b.lNegativeCoefficient);
          assert(a.dwPositiveSaturation==b.dwPositiveSaturation&&a.dwNegativeSaturation==b.dwNegativeSaturation&&a.lDeadBand==b.lDeadBand);
          if(pct==10)assert(std::abs(a.lOffset-(joystickPositionToFFBOffset(edge)-1.3*(joystickPositionToFFBOffset(x)-joystickPositionToFFBOffset(edge))))<5);
          if(pct==70)assert(a.lPositiveCoefficient>4900&&a.lPositiveCoefficient<5100);
          if(pct==90)assert(a.lPositiveCoefficient==0);
       }
       assert(sample(r,0,1)==5&&sample(65535,0,0)==5&&c.reverseLocked);
       assert(!sample(r,32767,0)&&c.reverseLocked);
       assert(sample(r,65534,1)==6);
       assert(!sample(edge,32767,0)&&!c.reverseLocked);
       assert(!sample(r,32767,0)&&sample(r,65534,0)==-1);
       assert(sample(r,65534,1)==-1&&!c.reverseLocked);
       assert(!sample(r,32767,1)&&c.reverseStatus==2);
       assert(!sample(r,65534,1));
       assert(!sample(edge,32767,1)&&c.reverseLocked);
       assert(sample(r,0,1)==5);
    }
    std::cout<<"PASS same 1.3 wall and taper at both speeds across 909 samples\n";
    std::cout<<"PASS 6+R overshoot 4 to 5, 6, wall range, seated R, pending inhibit and low-speed R at nine geometries\n";
 }
 {
   for(int id:{12,13})for(int direction:{-1,1})
   for(int width:{60,85,100})for(int position:{0,50,100})for(int shape=0;shape<4;shape++)
   for(int lock:{0,1,2})for(int clutch:{0,100}){
      Options a=o;a.layout=id;a.width=width;a.position=position;a.depth=100;a.size=35;
      a.channel=38;a.zone=39;a.detent=75;a.shape=shape;a.retention=50;
      Core c(a);c.lockAvailable=true;
      int count=int(c.pattern.slot_list.size())-2;
      int gear=direction<0?count-1:count;
      int edge=int(std::lround(c.pattern.slotPositionAsJoystick(c.pattern.slot_list.at(count-2))));
      int reverse=int(std::lround(c.pattern.slotPositionAsJoystick(c.pattern.slot_list.back())));
      auto step=[&](int x,int y,int limit,int now){return c.tick(x,y,clutch,0,20000,50,limit,now);};
      assert(!step(edge,32767,lock==1,0));
      assert(step(edge,32767+direction*30767,lock==1,10)==gear);
      auto slot=static_cast<DICONDITION*>(c.output.effects.at("slotSpring").params->lpvTypeSpecificParams);
      auto det=static_cast<DICONDITION*>(c.output.effects.at("detentSpring").params->lpvTypeSpecificParams);
      const long target=det->lOffset;
      long last=1;
      for(int i=0;i<=100;i++){
         int x=edge+(65535-edge)*i/100;
         assert(step(x,32767+direction*30767,lock!=0,500+5*i)==gear);
         assert(c.reverseStatus==lock&&c.pattern.heldSlot);
         assert(det->lOffset==target&&det->lPositiveCoefficient==-7500);
         assert(slot[0].lPositiveCoefficient==10000&&!slot[1].lPositiveCoefficient);
         long centre=joystickPositionToFFBOffset(edge),actual=joystickPositionToFFBOffset(x);
         assert(std::abs(slot[0].lOffset-(centre-1.3*(actual-centre)))<6);
         long pressure=std::clamp(slot[0].lOffset,-10000L,10000L)-actual;
         assert(pressure<=last+2);last=pressure;
      }
      assert(step(65535,32767+direction*27967,lock!=0,1010)==gear);
      if(!clutch)assert(c.lockPercent>0);
      assert(!step(65535,32767+direction*14767,lock!=0,1020));
      assert(!step(edge,32767,0,1030)&&!c.pattern.heldSlot);
      assert(step(edge,64000,0,1040)==count);
      assert(!step(edge,32767,0,1050));
      assert(!step(reverse,32767,0,1060));
      assert(step(reverse,64000,0,1070)==-1);
      assert(!step(reverse,32767,0,1080));
      assert(!step(reverse,2000,0,1090)&&!c.pattern.heldSlot);
   }
   std::cout<<"PASS 4/6+R both outer gears across 864 right sweeps, opposing offsets, detent, torque lock, withdrawal and reverse\n";
 }
 {
    for(int retention:{0,60})for(int sign:{-1,1}){
       Options a=o;a.layout=13;a.size=30;a.depth=100;a.channel=25;a.retention=retention;
       Core c(a);int gear=sign<0?5:6;
       auto step=[&](int x,int dist){return c.tick(x,32767+sign*dist,100,0,20000,0,1);};
       assert(!step(32000,0));
       assert(!step(37000,31000)); // outside normal entry width
       assert(!step(32000,0));
       assert(!step(44000,22767)); // outside normal entry depth
       assert(step(52000,30767)==gear&&step(65535,30767)==gear);
       assert(step(37000,30767)==gear&&step(44000,22767)==gear);
       assert(step(37000,22767)==gear&&step(43690,30767)==gear);
       assert(!step(43690,21000)&&!step(43690,0));
       assert(step(43690,31000)==gear);
       assert(step(32000,31000)==gear);
       assert(!step(32000,0)&&step(21845,31000)==gear-2);
    }
    std::cout<<"PASS lateral, depth and combined rebound, immediate entry, genuine withdrawal and adjacent rail rejection\n";
    Transmission tx;
    DICONDITION a[2]{};
    DIEFFECT d{};d.dwGain=500;d.cbTypeSpecificParams=sizeof a;d.lpvTypeSpecificParams=a;
    assert(!tx.same(d));tx.commit(d);assert(tx.same(d));
    a[1].lOffset=42;assert(!tx.same(d));tx.commit(d);a[1]={};assert(!tx.same(d));
    tx.commit(d);d.dwGain=600;assert(!tx.same(d));
    DIPERIODIC vib{500,0,0,20000};d.lpvTypeSpecificParams=&vib;d.cbTypeSpecificParams=sizeof vib;
    tx.commit(d);vib.dwPeriod++;assert(!tx.same(d));vib.dwPeriod--;assert(tx.same(d));
    DICONDITION small[2]{};small[0]={100,10000,10000,5000,5000,0};
    d.cAxes=2;d.cbTypeSpecificParams=sizeof small;d.lpvTypeSpecificParams=small;tx.commit(d);
    small[0].lOffset=108;assert(tx.nearSpring(d));
    small[0].lOffset=109;assert(!tx.nearSpring(d));
    small[0].lOffset=100;small[1].lPositiveCoefficient=1;assert(!tx.nearSpring(d));
    small[1]={};small[0].dwNegativeSaturation=4999;assert(!tx.nearSpring(d));
    Transmission channels[10]{};
    for(int t=0;t<121000;t+=4+(t%5)){
        int count=0;
        for(unsigned i=0;i<10;i++){
            auto& c=channels[i];if(c.due>(unsigned)t)continue;
            c.started(t,i,0);++count;
            assert(c.due>unsigned(t)&&c.due<=unsigned(t+(i<7?1000:400)));
            assert(c.expires==unsigned(t+(i<7?2000:1000)));
        }
        if(t==0)assert(count==10);else assert(count<=1);
    }
    channels[0].started(124000,0,0);assert(channels[0].due==124100);
    Traffic stats;stats.latency(1,8);stats.latency(4,200);stats.latency(5,80);
    struct Report {int checkRate,pollRate,writeRate,startRate,skipRate,callUs,callKind;} s{};
    stats.writes=300;stats.publish(999,s);assert(!s.writeRate);stats.publish(1500,s);
    assert(s.writeRate==200&&s.callUs==200&&s.callKind==4&&!stats.writes);
    std::cout<<"PASS payload, Y clear, gain, RPM, counters and renewal spread (10 channels, 4-8 ms ticks, peak 1 after startup)\n";
    Core stationary(o);int requests=0,writes=0;
    for(int i=0;i<1000;++i){
        stationary.tick(32767,32767,100,0,20000);
        auto& slot=stationary.output.effects.at("slotSpring");
        if(slot.dirty){
            ++requests;
            if(!slot.tx.same(*slot.params)){++writes;slot.tx.commit(*slot.params);}
            slot.dirty=false;
        }
    }
    assert(requests==1000&&writes==1);
    std::cout<<"PASS stationary simulated slot spring, 1000 requests, 1 parameter write\n";
 }
 Options seq=o;seq.layout=SeqLayout;seq.depth=50;seq.longitudinal=50;seq.size=20;seq.grind=seq.retention=0;
 assert(acceptable(seq));Core q(seq);
 auto stroke=[&](int d,int limit=0){return q.tick(32767,32767+d,0,150,20000,0,limit);};
 assert(!stroke(15000)&&!stroke(0)&&!stroke(-12000)&&stroke(-14000)==-1);
 assert(stroke(-15000)==-1&&!stroke(-8000)&&!stroke(-16000)&&!stroke(16000));
 assert(!stroke(0)&&stroke(15000)==1&&!q.grinding&&!q.lockPercent);
 auto n=q.output.effects.at("neutralSpring").params;
 assert(n->rgdwAxes[0]==DIJOFS_Y&&((DICONDITION*)n->lpvTypeSpecificParams)->lPositiveCoefficient==-5000);
 std::cout<<"PASS sequential direction, detent, centre Y, one stroke and neutral rearm\n";
 for(int sign : {-1,1}){
    assert(!stroke(0,sign)&&!stroke(sign*17000,sign));
    auto axis=(DICONDITION*)q.output.effects.at("slotSpring").params->lpvTypeSpecificParams;
    assert(axis[1].lPositiveCoefficient>0&&axis[1].lOffset*sign<0);
    assert(!stroke(0,sign)&&stroke(-sign*15000,sign)==-sign);
 }
 assert(!stroke(0,1)&&stroke(14000,0)==1);
 std::cout<<"PASS sequential limit wall, allowed opposite direction and telemetry loss\n";
 assert(releaseResult(false,false,false,false,true)==4);
 assert(releaseResult(true,true,false,false,true)==0);
 assert(releaseResult(true,false,true,true,true)==2);
 assert(releaseResult(false,false,false,true,true)==3);
 std::cout<<"PASS guide abort never masks uncertain cleanup or ownership loss\n";
 Startup recorded;recorded.begin(32766,29570,32767,0);
 int replayPhase=1;
 for(int ms=0;ms<=1800&&replayPhase>0;ms+=10)replayPhase=recorded.sample(32766,29570,ms,windowY(seq));
 assert(replayPhase==0&&windowY(seq)==4000&&seqThreshold(seq)==13106&&seqReset(seq)==6553);
 std::cout<<"PASS sequential guide settles at recorded X 32766 Y 29570\n";
 for(int sign:{-1,1}){
    auto click=(DICONDITION*)q.output.effects.at("detentSpring").params->lpvTypeSpecificParams;
    assert(!stroke(0)&&stroke(sign*14000)==sign&&click->lPositiveCoefficient==-7000);
    assert(!stroke(sign*6554)&&!q.sequential.armed&&!stroke(sign*15000));
    assert(!stroke(sign*6553)&&q.sequential.armed);
    assert(!stroke(sign*13105)&&stroke(sign*13106)==sign&&click->lPositiveCoefficient==-7000);
    assert(!stroke(sign*10000)&&!stroke(sign*14000));
 }
 std::cout<<"PASS partial return restores the detent in both directions without chatter\n";
 for(int depth=20;depth<=100;depth++)for(int size=5;size<=40;size++)for(int reset=10;reset<=85;reset++){
    Options v=seq;v.depth=depth;v.size=size;v.reset=reset;
    assert(acceptable(v)&&windowY(v)<=4000&&windowY(v)+250<=seqThreshold(v));
    assert(seqReset(v)>0&&seqReset(v)<seqThreshold(v));
    assert(Sequential::neutral(32767-seqReset(v),v)&&!Sequential::neutral(32768+seqReset(v),v));
 }
 for(int bad:{9,86}){Options v=seq;v.reset=bad;assert(!acceptable(v));}
 std::cout<<"PASS all 221616 sequential geometry combinations and reset bounds\n";
 for(int sign:{-1,1}){
    Options a=o;a.size=30;a.zone=25;a.retention=100;a.grind=100;a.depth=100;a.resistance=35;
    Core g(a);
    auto go=[&](int pct,int clutch=0,int t=0){return g.tick(32767,32767+sign*pct*32767/100,clutch,0,20000,100,0,t);};
    auto cap=[&](){return ((DICONDITION*)g.output.effects.at("detentSpring").params->lpvTypeSpecificParams)->dwPositiveSaturation;};
    int gear=sign<0?3:4;
    assert(!go(0)&&go(-99,100)==7-gear);
    assert(go(-40,0,300)==7-gear&&!g.grinding);
    assert(!go(0)&&!g.grinding);
    int prior=3500;
    for(int d:{30,46,70,89}){
       assert(!go(d)&&g.grinding&&cap()>unsigned(prior));
       assert(((DIPERIODIC*)g.output.effects.at("rumble").params->lpvTypeSpecificParams)->dwMagnitude>0);
       prior=cap();
    }
    assert(prior>=9800&&go(91)==gear&&!g.grinding&&cap()==3500);
    assert(go(80)==gear&&!g.grinding);
    assert(!go(0)&&!go(78)&&g.grinding);
    assert(!go(0)&&!g.grinding&&!go(78)&&g.grinding&&go(78,100)==gear&&!g.grinding);
    assert(!go(0));a.grind=0;g.tune(a);assert(go(78)==gear&&!g.grinding);
 }
 std::cout<<"PASS both directions: locked exit, neutral, rising entry cap, grind through 89%, capture, hold, abort, clutch and bypass\n";
 // Regression: interrupted 3rd/4th attempts, without sampling neutral.
 for(int layout:{0,13})for(int dir:{-1,1})for(int ms:{5,100})for(int torque:{0,60}){
    Options a=o;a.layout=layout;a.channel=25;a.depth=100;a.zone=30;a.size=30;
    a.grind=100;a.retention=torque;a.shape=3;a.mode=2;a.width=100;a.position=50;
    Core g(a);
    int x=int(std::lround(g.pattern.slotPositionAsJoystick(g.pattern.slot_list.at(2))));
    int off=int(.46*g.pattern.getSlotSpacingAsJoystick()),t=0;
    auto press=[&](int depth,int pedal=0,int dx=0){
       return g.tick(x+dx,32767+dir*(32767*depth/100),pedal,0,20000,0,0,t+=ms);
    };
    auto expect=[&](bool on){
       auto buzz=static_cast<DIPERIODIC*>(g.output.effects.at("rumble").params->lpvTypeSpecificParams);
       auto push=static_cast<DICONSTANTFORCE*>(g.output.effects.at("rumblePushback").params->lpvTypeSpecificParams);
       assert(g.grinding==on && (buzz->dwMagnitude>0)==on);
       assert(on ? push->lMagnitude*dir<0 : push->lMagnitude==0);
    };
    const int gear=dir==1?4:3;
    assert(!press(0));expect(false);
    for(int n=0;n<6;++n){
       assert(!press(80));expect(true);
       assert(!press(80,0,off));expect(false);
       assert(!press(65));expect(true);
       assert(!press(28));expect(false);
    }
    assert(press(92)==gear);expect(false);
    assert(!press(48));expect(false);
    for(int d:{47,46,45,46,47,46}){assert(!press(d));expect(false);}
    assert(!press(52));expect(true);
    assert(!press(58));expect(true);
    assert(!press(58,100));expect(false);
    assert(!press(58));expect(false);
    assert(!press(28));expect(false);
    assert(!press(55));expect(true);
    if(torque){assert(!press(93));expect(true);}
    assert(!press(0));expect(false);
    assert(press(94,100)==gear);expect(false);
    assert(!press(46));expect(false);
    assert(!press(55,0,off));expect(false);
    assert(!press(59));expect(false);
    assert(!press(64));expect(true);
    assert(!press(0));expect(false);
    assert(press(93)==gear);expect(false);
 }
 std::cout<<"PASS 5+R and 6+R grind retries, both directions, 5/100 ms, torque on/off, sideways slips, jitter, pedal and neutral reset\n";
 Startup observed;observed.begin(32766,29225,32767,0);
 int outcome=1;
 for(int t=0;t<=1800&&outcome>0;t+=10)outcome=observed.sample(32766,29225,t,windowY(o));
 assert(outcome==0&&observed.gain(100,1)==1);
 std::cout<<"PASS guide settles with recorded Y 29225 at standard neutral width\n";
 for(int i=0;i<6;++i){
   Core c(o);int x=i/2*32767,sgn=i%2?1:-1;
   auto step=[&](int offset,int clutch){return c.tick(x,32767+sgn*offset,clutch,300,20000);};
   auto spring=[&](const char* key){return (DICONDITION*)c.output.effects.at(key).params->lpvTypeSpecificParams;};
   assert(!step(0,100));
   assert(spring("neutralSpring")->lPositiveCoefficient==4000);
   assert(!step(3000,100));assert(!step(9500,0));
   assert(spring("slotSpring")[0].lPositiveCoefficient==10000);
   assert(spring("detentSpring")->lNegativeCoefficient==-10000);
   assert(spring("detentSpring")->dwPositiveSaturation==4900);
   assert(spring("detentSpring")->lDeadBand==2000);
   auto push=[&](){return ((DICONSTANTFORCE*)c.output.effects.at("rumblePushback").params->lpvTypeSpecificParams)->lMagnitude;};
   assert(c.grinding && push()*sgn<0); step(9500,100);assert(!push()&&spring("detentSpring")->dwPositiveSaturation==4000);
   assert(step(29000,0)==(i==5?-1:i+1));assert(!c.grinding);assert(spring("detentSpring")->lPositiveCoefficient==-7000);
   assert(!step(9500,0) && !c.grinding);assert(!step(0,0));
   auto e=(DIPERIODIC*)c.output.effects.at("engineVibration").params->lpvTypeSpecificParams;
   assert(e->dwPeriod==20000 && e->dwMagnitude==300);
   std::cout<<"PASS gate "<<i+1<<" centering, rail, entry, pushback direction, clutch, detent, exit, RPM\n";
 }
 for(int i=0;i<6;++i){
    Options a=o;a.retention=60;a.load=40;a.grind=100;a.depth=100;a.detent=100;a.friction=20;
    DICONDITION axes[2]={{0,2000,2000,10000,10000,0},{0,2000,2000,10000,10000,0}};
    DIEFFECT friction{};friction.lpvTypeSpecificParams=axes;
    Core c(a);c.output.addEffect("friction",{4,&friction});
    int x=i/2*32767,sign=i%2?1:-1;
    auto step=[&](int d,int cl,int throttle,int t){
       int g=c.tick(x,32767+sign*d,cl,0,20000,throttle,0,t);
       assert(axes[0].lPositiveCoefficient==2000&&axes[0].lNegativeCoefficient==2000);
       assert(axes[1].lPositiveCoefficient==2000&&axes[1].lNegativeCoefficient==axes[1].lPositiveCoefficient);
       return g;
    };
    auto force=[&](){return ((DICONSTANTFORCE*)c.output.effects.at("rumblePushback").params->lpvTypeSpecificParams)->lMagnitude;};
    auto det=[&](){return ((DICONDITION*)c.output.effects.at("detentSpring").params->lpvTypeSpecificParams)->lPositiveCoefficient;};
    int gear=i==5?-1:i+1;
    step(0,0,0,0);step(16000,0,0,1);assert(c.grinding&&force()*sign<0);
    assert(step(32000,100,0,10)==gear&&!force()&&det()==-10000);
    assert(step(29000,0,100,259)==gear&&!c.lockPercent&&!force()&&!c.released);
    assert(step(29000,0,100,260)==gear&&!c.lockPercent);
    step(32000,0,0,270);
    assert(step(31700,0,100,280)==gear&&!c.lockPercent);
    assert(step(31400,0,0,290)==gear&&c.lockPercent>0&&c.lockPercent<60);
    assert(step(31000,0,0,300)==gear&&c.lockPercent==60&&det()==-10000&&!force());
    assert(step(31000,0,100,310)==gear&&c.lockPercent==100);
    assert(c.torqueCondition.lOffset==10000*sign&&c.torqueCondition.lPositiveCoefficient==-10000);
    assert(step(31000,50,50,320)==gear&&c.lockPercent==40);
    assert(step(31000,99,100,330)==gear&&c.lockPercent==1&&det()==-10000);
    step(31000,100,100,340);assert(!c.lockPercent&&det()==-10000);
    step(31000,0,100,350);assert(!c.lockPercent);
    step(32000,0,0,360);
    assert(step(30300,0,0,368)==gear&&c.lockPercent==60);
    assert(step(30034,0,0,370)==gear&&c.lockPercent==60);
    for(int d:{30033,31000,29000,25000}){
        assert(step(d,0,100,380)==gear&&!c.released&&c.lockPercent==100&&!c.grinding&&!force()&&det()==-10000);
    }
    for(int d:{24000,14000})assert(step(d,0,100,385)==gear&&c.exitTenths==750&&c.exitCap==100);
    for(int d:{8191,8000,7000})assert(!step(d,0,100,390)&&!c.grinding&&!force()&&!c.lockPercent);
    assert(!step(0,0,0,400)&&!c.released);
    assert(step(32000,100,0,410)==gear);
    a.grind=0;c.tune(a);step(31000,0,0,670);assert(c.lockPercent==60&&!c.grinding);
    a.retention=0;c.tune(a);assert(step(29000,0,0,680)==gear&&!c.lockPercent&&det());
    a.retention=60;c.tune(a);c.lockAvailable=false;
    step(32000,0,0,690);assert(step(28000,0,0,1000)==gear&&!c.lockPercent&&det());
    std::cout<<"PASS gate "<<i+1<<" settle, Y spring, unchanged friction, clutch, independent gear and detent, no exit grind, fallback\n";
 }
 for(int throttle:{0,50,100})for(int gear:{3,4})for(int cl:{0,99,100}){
    Options v=o;v.layout=13;v.depth=100;v.retention=60;v.detent=100;v.grind=0;
    Options ref=v;ref.retention=0;Core c(v),base(ref);
    const int x=int(std::lround(c.pattern.slotPositionAsJoystick(c.pattern.slot_list.at(gear-1))));
    double prev=0;
    auto compare=[&](int d,int t){
       int y=32767+(gear==3?-1:1)*(32767-d),xx=x+(t%13)-6;
       int g=c.tick(xx,y,cl,250,17000,throttle,0,t);
       auto& extra=c.output.effects.at("torqueSpring");
       assert(extra.params->cAxes==1&&extra.params->rgdwAxes[0]==DIJOFS_Y&&extra.params->dwDuration==2000000);
       assert(extra.params->lpvTypeSpecificParams!=c.output.effects.at("detentSpring").params->lpvTypeSpecificParams);
       auto& spring=c.torqueCondition;
       assert(spring.lPositiveCoefficient==-100*c.lockPercent&&spring.lNegativeCoefficient==spring.lPositiveCoefficient);
       if(c.lockPercent){
          assert(spring.lOffset==(gear==3?-10000:10000));
          assert((gear==3?-1:1)*(spring.lOffset-joystickPositionToFFBOffset(y))>0);
       }else assert(!spring.lOffset);
       int ordinary=base.tick(xx,y,cl,250,17000,throttle,0,t);
       if(d<=8191||cl==100)assert(g==ordinary);
       for(auto name:{"detentSpring","slotSpring"}){
          if(std::string(name)=="detentSpring"&&cl!=100&&t>=300&&g){
             auto cap=(DICONDITION*)c.output.effects.at(name).params->lpvTypeSpecificParams;
             assert(cap->dwPositiveSaturation==100u*c.exitCap&&cap->dwNegativeSaturation==100u*c.exitCap);
             assert(cap->lPositiveCoefficient==-10000&&cap->lDeadBand==0);
             continue;
          }
          auto a=c.output.effects.at(name).params,z=base.output.effects.at(name).params;
          auto left=(DICONDITION*)a->lpvTypeSpecificParams,right=(DICONDITION*)z->lpvTypeSpecificParams;
          for(unsigned j=0;j<a->cAxes;j++){
             auto l=left[j],r=right[j];
             assert(l.lOffset==r.lOffset&&l.lPositiveCoefficient==r.lPositiveCoefficient&&l.lNegativeCoefficient==r.lNegativeCoefficient&&l.dwPositiveSaturation==r.dwPositiveSaturation&&l.dwNegativeSaturation==r.dwNegativeSaturation&&l.lDeadBand==r.lDeadBand);
          }
       }
       assert(!((DICONSTANTFORCE*)c.output.effects.at("rumblePushback").params->lpvTypeSpecificParams)->lMagnitude);
       return g;
    };
    compare(32767,0);compare(0,1);
    double weight=(60+40*throttle/100)*(100-cl)/10000.;
    int edge=int(std::ceil(32767*std::min(.71,.75-.50*weight)));
    for(int d=0;d<=32767;d++){
       bool held=32767-d>=edge;
       assert(compare(d,300+d)==(held?gear:0));
       if(!held||cl==100)assert(!c.lockPercent&&!c.torqueCondition.lOffset&&!c.exitTenths);
       if(held&&cl==0){
          if(d>=984)assert(c.lockPercent==60+40*throttle/100);
          double contribution=c.lockPercent*std::abs(joystickPositionToFFBOffset(32767+(gear==3?-1:1)*(32767-d))-c.torqueCondition.lOffset)/10000.;
          assert(contribution>=prev);prev=contribution;
       }
    }
 }
 std::cout<<"PASS 6+R 589824 withdrawal samples, expected loaded exit, monotonic spring and unchanged rails\n";
 for(int dir:{-1,1})for(int throttle:{0,100})for(int vibration:{0,500}){
    Options v{2,100,100,90,50,30,15,75,39,100,5};
    v.layout=13;v.channel=38;v.longitudinal=15;v.damper=25;v.retention=50;v.load=40;v.size=35;v.shape=3;
    Core c(v);int t=0;
    auto step=[&](int pct,int clutch){
       return c.tick(c.homeX(),32767+dir*(32767*pct/100),clutch,vibration,20000,throttle,0,t+=5);
    };
    int gear=dir<0?3:4;
    assert(!step(0,100)&&step(90,100)==gear);
    for(int i=0;i<60;i++)assert(step(90,0)==gear);
    for(int pct:{89,88,87,88,89,90,91,90,87}){
       assert(step(pct,0)==gear);
       assert(c.torqueCondition.lOffset==(pct<90?dir*9000:0));
       if(pct==87)assert(c.lockPercent==(throttle?90:50));
    }
    assert(step(87,100)==gear&&!c.lockPercent&&!c.torqueCondition.lOffset);
    assert(!step(0,100));
 }
 std::cout<<"PASS 90% third/fourth torque target, overtravel, throttle, vibration and clutch release\n";
 for(int depth=65;depth<=100;depth++)for(int size=5;size<=40;size++)for(int dir:{-1,1})for(int channel:{5,20,30}){
    Options v=o;v.depth=depth;v.retention=100;v.size=size;v.grind=0;v.channel=channel;
    Core spring(v);
    auto& condition=spring.torqueCondition;
    int end=32767*depth/100;
    auto pull=[&](int delta,int ms,int pedal=0){
       return spring.tick(32767,32767+dir*(end-delta),pedal,0,20000,0,0,ms);
    };
    int normal=end-int(std::ceil(32767.*depth*(100-size)/10000.));
    int last=end-int(std::ceil(32767.*(channel+5)/100.));
    pull(end,0,100);assert(!pull(normal+1,1));
    int gear=pull(normal,2);assert(gear);
    assert(pull(0,300)==gear&&!condition.lPositiveCoefficient);
    assert(pull(last,310)==gear&&condition.lPositiveCoefficient==-10000);
    assert(dir*condition.lOffset==depth*100);
    assert(!pull(last+1,350)&&spring.released&&!condition.lPositiveCoefficient&&!condition.lOffset);
    assert(!pull(0,370)&&!condition.lPositiveCoefficient);
    pull(end,380);assert(pull(0,400)==gear);
    assert(pull(normal+1,700)==gear);
    // Clutch clears the torque boost immediately. The ordinary hold margin remains.
    assert(pull(normal+1,710,100)==gear&&!condition.lPositiveCoefficient&&!condition.lOffset);
    assert(!pull(normal+int(std::ceil(.04*end))+3,715,100));
    assert(!pull(0,720));
 }
 std::cout<<"PASS 7776 depth, size, neutral width and direction combinations, normal entry, clearance, clutch release, no relatch\n";
 {
    Options v=o;v.depth=100;v.retention=60;v.load=40;v.resistance=35;v.size=25;
    Core g(v);
    auto step=[&](int y,int cl,int th,int t){return g.tick(32767,32767-y,cl,0,20000,th,0,t);};
    auto& e=g.output.effects.at("detentSpring");
    auto cap=[&](){return static_cast<DICONDITION*>(e.params->lpvTypeSpecificParams)->dwPositiveSaturation;};
    step(0,0,0,0);assert(step(32000,0,0,1)==3);
    assert(step(32000,0,100,250)==3&&cap()==3500);
    e.dirty=false;assert(step(32000,0,0,251)==3&&g.exitTenths==550&&cap()==7400&&e.dirty);
    e.dirty=false;assert(step(32000,0,100,260)==3&&g.exitTenths==750&&cap()==10000&&e.dirty);
    assert(step(20000,50,100,270)==3&&g.exitTenths==500&&cap()==6800);
    assert(!step(20000,100,100,280)&&cap()==3500&&!g.lockPercent);
    assert(!step(32000,0,100,290)&&cap()==3500);
    step(0,0,0,300);assert(step(32000,0,100,310)==3);
    assert(step(10000,0,100,610)==3);
    assert(!step(10000,0,0,620)&&cap()==3500);
    assert(!step(10000,0,100,630));
    step(0,0,0,640);assert(step(32000,0,100,650)==3);
    g.lockAvailable=false;assert(!step(20000,0,100,950)&&!g.exitTenths&&cap()==3500);
 }
 std::cout<<"PASS 250ms settle, stationary cap updates, clutch contraction, throttle lift, fallback and rearm\n";
 {
    Options v=o;v.retention=100;v.depth=100;v.size=25;
    Core c(v); c.tick(32767,32767,0,0,20000,0,0,0);
    assert(c.tick(32767,0,0,0,20000,0,0,1)==3);
    assert(c.tick(32767,18000,0,0,20000,0,0,300)==3&&c.exitTenths==750);
    assert(c.tick(65534,0,0,0,20000,0,0,310)==3);
    assert(c.exitTenths==750&&!c.lockPercent&&!c.torqueCondition.lPositiveCoefficient);
    assert(static_cast<DICONDITION*>(c.output.effects.at("detentSpring").params->lpvTypeSpecificParams)->lPositiveCoefficient==-v.detent*100);
    assert(c.tick(32767,0,0,0,20000,0,0,315)==3);
    assert(!c.tick(32767,32767,0,0,20000,0,0,320));
    assert(c.tick(65534,0,0,0,20000,0,0,330)==5);
 }
 std::cout<<"PASS sideways motion retains third and its detent until withdrawal\n";
 for(int dir:{-1,1})for(int clutch:{0,100})for(int grind:{0,100}){
    Options v=o;v.layout=13;v.retention=100;v.depth=100;v.grind=grind;v.zone=25;
    Core g(v);
    int x=int(std::lround(g.pattern.slotPositionAsJoystick(g.pattern.slot_list.at(2))));
    auto pos=[&](int y,int t,int pedal){return g.tick(x,32767+dir*y,pedal,0,20000,100,0,t);};
    pos(0,0,100);assert(pos(32767,10,100)==(dir<0?3:4));
    for(int d=32767;d>=-16000;d--){
       pos(d,310+32767-d,clutch);
       bool grindExpected=grind&&clutch==0&&d<=-8192;
       assert(g.grinding==grindExpected);
       if(d<8192||clutch==100)assert(!g.lockPercent&&!g.torqueCondition.lPositiveCoefficient);
       auto push=((DICONSTANTFORCE*)g.output.effects.at("rumblePushback").params->lpvTypeSpecificParams)->lMagnitude;
       auto buzz=((DIPERIODIC*)g.output.effects.at("rumble").params->lpvTypeSpecificParams)->dwMagnitude;
       if(!grindExpected)assert(!push&&!buzz);
       if(d==-16000&&grindExpected)assert(push*dir>0&&buzz);
    }
 }
 std::cout<<"PASS continuous 3 to 4 and 4 to 3, quiet exit, neutral and conditional opposite entry grind\n";
 assert(!q.output.effects.count("torqueSpring"));
 std::cout<<"PASS sequential has no retention channel\n";
 Options center=o;center.longitudinal=20;
 Core yTest(center);
 auto fore=[&](){return ((DICONDITION*)yTest.output.effects.at("slotSpring").params->lpvTypeSpecificParams)[1];};
 for(int x=0;x<=65535;x+=257){
     assert(!yTest.tick(x,31097,0,0,20000));assert(!yTest.grinding);
     assert(fore().lPositiveCoefficient>=2000 && fore().lNegativeCoefficient>=2000);
 }
 yTest.tick(32767,31097,100,0,20000);assert(fore().lOffset==0&&fore().lPositiveCoefficient==2000);
 yTest.tick(32767,32767+5600,100,0,20000);assert(fore().lPositiveCoefficient<2000);
 yTest.tick(32767,32767+14000,100,0,20000);assert(!fore().lPositiveCoefficient);
 center.longitudinal=0;yTest.tune(center);yTest.tick(32767,31097,100,0,20000);
 assert(!fore().lPositiveCoefficient);
 std::cout<<"PASS neutral Y across rails, gate fade and live disable\n";
 Options profile=o;profile.retention=100;profile.load=100;profile.depth=65;profile.channel=30;
 profile.size=40;profile.grind=0;profile.longitudinal=100;
 Core shortGate(profile);
 for(int sign : {-1,1}){
    for(int d=0;d<=22000;d+=100)shortGate.tick(32767,32767+sign*d,100,0,20000,100);
    for(int d=22000;d>=0;d-=100){
       shortGate.tick(32767,32767+sign*d,0,0,20000,100,0,300);
       assert(shortGate.lockPercent>=0&&shortGate.lockPercent<=100&&!shortGate.grinding);
       if(d==20500)assert(shortGate.lockPercent==100);
       if(d==17000)assert(!shortGate.released&&shortGate.lockPercent==100);
       if(d<=9800)assert(shortGate.lockPercent==0);
    }
 }
 std::cout<<"PASS reduced slot depth, widest channel, boost saturation and neutral release\n";
 profile.mode=0;profile.gain=0;profile.grind=profile.rpm=0;
 Core monitor(profile);assert(!monitor.output.effects.count("torqueSpring"));
 monitor.tick(32767,32767,0,0,20000,100);
 assert(monitor.tick(32767,15000,0,0,20000,100)==3&&!monitor.lockPercent&&!monitor.grinding);
 std::cout<<"PASS monitoring detects gear without torque lock or grind\n";
 Options limits=o;limits.channel=5;assert(acceptable(limits)&&windowY(limits)==1438);
 limits.channel=30;assert(acceptable(limits)&&windowY(limits)==4000);
 limits.channel=45;assert(acceptable(limits));limits.channel=46;assert(!acceptable(limits));
 std::cout<<"PASS channel range and startup tolerance\n";
 Core quick(o);
 quick.tick(32767,32767,100,0,40000);
 quick.tick(32767,22000,100,0,40000);
 auto wall=(DICONDITION*)quick.output.effects.at("slotSpring").params->lpvTypeSpecificParams;
 assert(wall->lPositiveCoefficient==10000);
 assert(quick.tick(32767,3000,100,0,40000)==3);
 assert(quick.tick(65535,3000,100,0,40000)==3);
 std::cout<<"PASS direct neutral-to-entry update and cross-slot rejection\n";
 // Sweep across every seated rail, including reverse. No neighbouring
 // position can change the gear or replace the original detent.
 for(int layout:{0,1,2,3,12,13,14,ClassicFiveR})
 for(int width:{60,100})for(int clutch:{0,100})for(int shape:{0,1,2,3}){
    Options v=o;v.layout=layout;v.width=width;v.depth=100;v.channel=38;
    v.size=35;v.retention=50;v.shape=shape;v.detent=75;
    Core c(v);int clock=0;
    for(auto& slot:c.pattern.slot_list){
       if(!slot.isEnabled())continue;
       int target=slot.number?slot.number:-1;
       int x=std::lround(c.pattern.slotPositionAsJoystick(slot));
       int side=slot.isOrientationFwd()?-1:1;
       auto go=[&](int a,int depth){return c.tick(a,32767+side*depth,clutch,0,20000,0,0,clock+=5);};
       assert(!go(x,0)&&go(x,31000)==target);
       auto axis=[&](const char* n){return static_cast<DICONDITION*>(c.output.effects.at(n).params->lpvTypeSpecificParams)[0];};
       auto offset=axis("detentSpring").lOffset;
       for(int pos:{0,10922,21845,32767,43690,54612,65535,x}){
          assert(go(pos,31000)==target&&!c.grinding);
          auto rail=axis("slotSpring"), det=axis("detentSpring");
          assert(det.lOffset==offset&&det.lPositiveCoefficient==-7500);
          if(std::abs(pos-x)>10)assert((rail.lOffset-joystickPositionToFFBOffset(pos))*(pos-x)<0);
       }
       assert(!go(x,16000)&&!go(x,0));
    }
 }
 std::cout<<"PASS all 8 H layouts retain each seated gear through lateral sweeps and release on withdrawal\n";
 assert(AllPatterns.size()==7);
 int open=0,closed=0;
 for(int id:{0,1,2,3,12,13,14}){
   auto& def=AllPatterns.at(id);
   for(int width : {60,100}){
     Options conf=o;conf.layout=id;conf.depth=100;conf.width=width;
     assert(acceptable(conf));
     for(int j=0;j<int(def.slot_numbers.size());++j){
       Core g(conf);auto& slot=g.pattern.slot_list.at(j);
       int x=int(std::lround(g.pattern.slotPositionAsJoystick(slot)));
       int sign=j%2==0?-1:1;
       int target=def.slot_numbers.at(j);
       int y=32767+sign*31000;
       // Adopt a lever already in the detent, without a prior neutral sample.
       int gear=g.tick(x,y,100,0,20000);
       assert(gear==(target<0?0:target==0?-1:target));
       auto rail=(DICONDITION*)g.output.effects.at("slotSpring").params->lpvTypeSpecificParams;
       if(target<0){
          ++closed;assert(rail[1].lPositiveCoefficient>0);
          assert(!((DICONDITION*)g.output.effects.at("detentSpring").params->lpvTypeSpecificParams)->lPositiveCoefficient);
       }else ++open;
       assert(!g.tick(x,32767,100,0,20000));
       for(int d=0;d<=31000;d+=500)gear=g.tick(x,32767+sign*d,100,0,20000);
       assert(gear==(target<0?0:target==0?-1:target));
       if(target>=0){
          conf.retention=60;g.tune(conf);
          assert(g.tick(x,y,0,0,20000)==gear);
          assert(g.tick(x,32767+sign*30000,0,0,20000,0,0,300)==gear&&g.lockPercent==60);
          assert(g.tick(x,32767+sign*29000,0,0,20000,0,0,310)==gear&&g.lockPercent==60&&!g.released);
          assert(g.tick(x,y,0,0,20000,0,0,320)==gear&&!g.lockPercent);
          assert(g.tick(x,32767+sign*18000,0,0,20000,0,0,330)==gear&&g.exitTenths==550);
          assert(!g.tick(x,32767+sign*14000,0,0,20000,0,0,340)&&g.released);
          assert(!g.tick(x,y,0,0,20000,0,0,350));
          assert(!g.tick(x,32767,0,0,20000)&&!g.released);
       }
       Startup guide;guide.begin(x,y,32767,0);
       int phase=1,reference=x;
       for(int ms=0;ms<=10000&&phase;ms+=10){
         phase=guide.sample(x,y,ms,2600);
         assert(phase>=0);
         if(phase==1)assert(guide.tx==reference);
         else assert(guide.ty==32767);
         x=guide.tx;y=guide.ty;
       }
       assert(!phase&&x==32767&&y==32767);
     }
     if(def.wall_flags){
       Core w(conf);int dir=def.wall_flags==SLOT_WALL_LEFT?-1:1;
       double edge=dir<0?w.pattern.getPatternLeftMinimumAsJoystick():w.pattern.getPatternRightMaximumAsJoystick();
       double gap=w.pattern.getSlotSpacingAsJoystick();
       auto rail=(DICONDITION*)w.output.effects.at("slotSpring").params->lpvTypeSpecificParams;
       int x=int(std::lround(edge-dir*.5*gap));
       w.tick(x,32767,100,0,20000);
       assert(rail[0].lPositiveCoefficient==10000);
       assert(dir*(rail[0].lOffset-joystickPositionToFFBOffset(x))<0);
       w.tick(int(std::lround(edge-dir*.3*gap)),32767,100,0,20000);
       assert(rail[0].lPositiveCoefficient>4000&&rail[0].lPositiveCoefficient<6000);
       w.tick(int(std::lround(edge)),32767,100,0,20000);
       assert(rail[0].lPositiveCoefficient==0);
     }
   }
   std::cout<<"PASS "<<def.name<<" open/closed positions, wall flags, guide path at 60% and 100% width\n";
 }
 std::cout<<open<<" enabled and "<<closed<<" closed position cases\n";
 Core between(o);
 for(int j=0;j<4;j++){
    assert(!between.tick(15000,2000,100,0,20000));
    auto d=(DICONDITION*)between.output.effects.at("detentSpring").params->lpvTypeSpecificParams;
    assert(!d->lPositiveCoefficient);
 }
 std::cout<<"PASS no false detent on an off-rail cold start\n";
 for(int width:{60,100})for(int shape=0;shape<4;shape++){
    Options a=o;a.layout=ClassicFiveR;a.width=width;a.depth=100;a.shape=shape;
    assert(acceptable(a));Core c(a);
    int x=int(std::lround(c.pattern.slotPositionAsJoystick(c.pattern.slot_list.back())));
    auto step=[&](int y,int lock){return c.tick(x,y,100,0,20000,0,lock);};
    assert(!step(32767,1)&&c.reverseStatus==1);
    assert(step(2000,1)==5&&!step(32767,1));
    assert(!step(64000,1));
    auto axes=static_cast<DICONDITION*>(c.output.effects.at("slotSpring").params->lpvTypeSpecificParams);
    assert(axes[1].lPositiveCoefficient>0&&axes[1].lOffset==0&&axes[1].lDeadBand==a.channel*100);
    assert(!step(64000,0)&&!step(32767,0)&&step(64000,0)==-1);
    assert(step(64000,1)==-1&&c.reverseStatus==2);
    assert(!step(32767,1)&&c.reverseStatus==1&&!step(64000,1));
    assert(!step(32767,0)&&step(64000,0)==-1);
 }
 std::cout<<"PASS classic 5+R blocks reverse with physical spring, preserves fifth and seated reverse, reopens in neutral\n";
 for(int id:{12,13}){
    Options a=o;a.layout=id;a.depth=100;Core c(a);
    int outer=int(c.pattern.slot_list.size())-2;
    int edge=int(std::lround(c.pattern.slotPositionAsJoystick(*c.pattern.getWallSlot(SLOT_WALL_RIGHT))));
    auto step=[&](int x,int y,int lock){return c.tick(x,y,100,0,20000,0,lock);};
    assert(!step(edge,32767,1)&&step(65535,64000,1)==outer);
    assert(!step(edge,32767,0)&&!step(65535,32767,0)&&step(65535,64000,0)==-1);
    assert(step(65535,64000,1)==-1&&c.reverseStatus==2);
    assert(!step(65535,32767,1)&&!step(65535,64000,1));
 }
 std::cout<<"PASS dedicated reverse lock, occupied and pending behaviour across 4/6+R\n";
 // Closed lanes resist from the lip, without a loaded spring or gear event.
 for(int id:{1,2,3,12,13,ClassicFiveR})for(int width:{60,100})
 for(int shape:{0,1,2,3})for(int channel:{20,38,45})for(int clutch:{0,100}){
   Options a=o;a.layout=id;a.width=width;a.depth=100;a.shape=shape;a.channel=channel;
   a.zone=39;a.grind=100;a.size=35;
   Core c(a);
   for(auto& lane:c.pattern.slot_list){
      if(id==ClassicFiveR?lane.number!=0:lane.isEnabled())continue;
      int x=std::lround(c.pattern.slotPositionAsJoystick(lane));
      int sign=lane.isOrientationFwd()?-1:1;
      auto go=[&](int d){return c.tick(x,32767+sign*d,clutch,0,20000,0,id==ClassicFiveR);};
      assert(!go(0));
      int lip=int(c.pattern.neutralRadius());
      assert(!go(lip));
      for(int d:{lip+1,lip+50,18000,25000,32000,lip+5}){
         assert(!go(d)&&!c.grinding&&!c.manager.button());
         auto axis=static_cast<DICONDITION*>(c.output.effects.at("slotSpring").params->lpvTypeSpecificParams)[1];
         assert(axis.lOffset==0&&axis.lDeadBand==channel*100&&axis.lPositiveCoefficient==10000);
         assert(!static_cast<DICONDITION*>(c.output.effects.at("detentSpring").params->lpvTypeSpecificParams)->lPositiveCoefficient);
      }
      assert(!go(0));
   }
 }
 std::cout<<"PASS closed half-slots and locked classic reverse, both directions and clutch extremes, lip anchor and no grind\n";
 for(int id:{1,2,3})for(int width:{60,85,100})for(int position:{0,50,100})for(int shape:{0,1,2,3}){
   Options a=o;a.layout=id;a.width=width;a.depth=100;a.position=position;a.shape=shape;
   Core c(a);
   auto column=[&](int i){return int(std::lround(c.pattern.slotPositionAsJoystick(c.pattern.slot_list[i])));};
   int r=column(0),edge=column(2);
   auto go=[&](int x,int y,int lock){return c.tick(x,y,100,0,20000,0,lock);};
   assert(!go(edge,32767,1)&&c.reverseLocked);
   for(int y:{1000,64000}){
      int gear=y<32767?1:2;
      assert(go(r,y,1)==gear&&go(0,y,1)==gear);
      assert(!go(edge,32767,0)&&!c.reverseLocked);
      assert(go(edge,y,0)==gear&&go(r,y,0)==gear&&go(0,y,0)==gear);
      assert(!go(edge,32767,1));
   }
   assert(!go(edge,32767,0)&&!go(r,32767,0)&&go(r,1000,0)==-1);
   assert(go(r,1000,1)==-1&&c.reverseStatus==2);
   assert(!go(r,32767,1)&&!go(r,1000,1));
   assert(!go(edge,32767,1)&&c.reverseLocked);
 }
 std::cout<<"PASS R+4, R+5, R+6 speed lock, occupied reverse, pending, overshoot and seated first/second\n";
 Options bad=o;bad.layout=18;assert(!acceptable(bad));bad.layout=-1;assert(!acceptable(bad));
 Startup stall;stall.begin(100,100,32767,0);
 int phase=1;
 for(int ms=0;ms<3000&&phase>0;ms+=10){phase=stall.sample(100,100,ms,2600);assert(stall.ty<=4100);}
 assert(phase==-5);
 Startup fast;fast.begin(0,0,32767,0);assert(fast.sample(0,5000,10,2600)==-3);
 Startup late;late.begin(0,0,32767,0);assert(late.sample(0,0,101,2600)==-2);
 Startup timeout;timeout.begin(0,0,32767,0);assert(timeout.sample(0,0,12001,2600)==-1);
 Startup away;away.begin(20000,10000,32767,0);
 for(int ms=0;ms<=100;ms+=10)phase=away.sample(20000,10000-20*ms,ms,2600);
 assert(phase==-4);
 std::cout<<"PASS target lead bound, stalled, overspeed, late, timeout, wrong direction and layout bounds\n";
 for(int dt=1;dt<=10;dt++)for(int goal:{1,3,5,25,50,100}){
    GainRamp h;h.handoverTarget=goal;
    for(int t=0;t<=500;t+=dt)assert(h.next(goal,t)==std::min(goal,3+t/5));
 }
 GainRamp delayed;delayed.handoverTarget=100;
 assert(delayed.next(100,0)==3&&delayed.next(100,90)==5&&delayed.next(100,91)==5);
 assert(delayed.next(1,92)==1&&delayed.next(100,102)==1);
 std::cout<<"PASS guided handover across 1-10 ms intervals, delay bound and live edits\n";
 GainRamp r;assert(r.next(100,1)==3);for(int i=1;i<=97;++i)r.next(100,1+i*50);
 assert(r.value==100 && r.next(5,4852)==5);
 assert(acceptable(o));o.gain=100;assert(acceptable(o));o.gain=101;assert(!acceptable(o));o.gain=5;
 std::cout<<"PASS centring, settle, divergence, timeout, gain ramp and bounds\n";
 o.depth=100;o.size=25;o.zone=25;o.grindRpm=1500;
 Core live(o);live.tick(32767,32767,100,0,20000);
 assert(!live.tick(32767,32767+24000,100,0,20000));
 assert(live.tick(32767,32767+25000,100,0,20000)==4);
 o.size=15;live.tune(o);assert(!live.tick(32767,32767+25000,100,0,20000));
 o.grind=0;live.tune(o);live.tick(32767,32767,100,0,20000);live.tick(32767,46000,0,0,20000);
 assert(!live.grinding);o.grind=100;live.tune(o);live.tick(32767,46000,0,0,20000);
 assert(live.grinding);
 auto rumble=(DIPERIODIC*)live.output.effects.at("rumble").params->lpvTypeSpecificParams;
 assert(rumble->dwPeriod==40000 && rumble->dwMagnitude>0);
 for(int hz=10;hz<=200;hz++){ o.grindRpm=hz*60;live.tune(o);live.tick(32767,46000,0,0,20000);assert(rumble->dwMagnitude>0 && rumble->dwPeriod==1000000/hz); }
 std::cout<<"PASS live grind 10 through 200 Hz including 5000 us period at 200 Hz\n";
 live.tick(32767,46000,100,0,20000);assert(!rumble->dwMagnitude);
 std::cout<<"PASS live detent resize, grind enable, 1500 RPM and cancellation\n";
 o.mode=0;o.gain=o.grind=o.rpm=0;
 Core c(o);assert(c.output.effects.size()==3);
 for(int x=0;x<=65535;x+=257)for(int y=0;y<=65535;y+=257)c.tick(x,y,100,0,40000);
 std::cout<<"PASS 65536 position samples with telemetry effects absent\n";
}
