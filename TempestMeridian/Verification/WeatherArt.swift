// Illustrations for the field guide. Run from the project root on macOS:
// swift Verification/WeatherArt.swift
// All 30 miniatures share one material and one texture in the player.
import CoreGraphics
import Foundation
import ImageIO

typealias Point = (Double, Double)
let w = 2048, h = 2048
let space = CGColorSpace(name: CGColorSpace.sRGB)!
let g = CGContext(data:nil, width:w, height:h, bitsPerComponent:8, bytesPerRow:w*4,
                  space:space, bitmapInfo:CGImageAlphaInfo.premultipliedLast.rawValue)!
g.translateBy(x:0,y:Double(h))
g.scaleBy(x:1,y:-1)
g.setLineJoin(.round)
g.setLineCap(.round)
var seed:UInt64=704
func rnd(_ top:Double = 1) -> Double {
    seed = seed &* 6364136223846793005 &+ 1442695040888963407
    return top * Double(seed >> 40)/16777216.0
}
func ink(_ c:Int,_ opacity:Double=1) -> CGColor {
    CGColor(colorSpace:space, components:[Double(c>>16)/255,Double((c>>8)&255)/255,Double(c&255)/255,opacity])!
}
func at(_ v:Point)->CGPoint { CGPoint(x:v.0,y:v.1) }
func poly(_ c:Int, _ v:[Point], _ a:Double=1) {
    g.setFillColor(ink(c,a)); g.addLines(between:v.map(at)); g.closePath();g.fillPath()
}
func line(_ c:Int,_ d:Double,_ v:[Point],_ a:Double=1) {
    g.setStrokeColor(ink(c,a));g.setLineWidth(d)
    g.addLines(between:v.map(at));g.strokePath()
}
func box(_ c:Int,_ x:Double,_ y:Double,_ dx:Double,_ dy:Double,_ a:Double=1) {
    g.setFillColor(ink(c,a));g.fill(CGRect(x:x,y:y,width:dx,height:dy))
}
func oval(_ c:Int,_ x:Double,_ y:Double,_ r:Double,_ ry:Double,_ a:Double=1) {
    g.setFillColor(ink(c,a));g.fillEllipse(in:CGRect(x:x-r,y:y-ry,width:r*2,height:ry*2))
}
func glow(_ c:Int,_ x:Double,_ y:Double,_ radius:Double,_ a:Double=1) {
    let gradient=CGGradient(colorsSpace:space,colors:[ink(c,a),ink(c,0)] as CFArray,locations:nil)!
    g.drawRadialGradient(gradient,startCenter:at((x,y)),startRadius:0,endCenter:at((x,y)),endRadius:radius,options:[])
}
func sky(_ a:Int,_ b:Int,_ top:Double=0,_ bottom:Double=185) {
    let gradient=CGGradient(colorsSpace:space,colors:[ink(a),ink(b)] as CFArray,locations:nil)!
    g.drawLinearGradient(gradient,start:at((0,top)),end:at((0,bottom)),options:[.drawsBeforeStartLocation,.drawsAfterEndLocation])
}
func ring(_ c:Int,_ x:Double,_ y:Double,_ r:Double,_ d:Double,_ a:Double=1) {
    g.setStrokeColor(ink(c,a));g.setLineWidth(d)
    g.strokeEllipse(in:CGRect(x:x-r,y:y-r,width:r*2,height:r*2))
}
let cream=0xFFF9E5, ice=0xDCFFFF, inkBlue=0x132745
func sun(_ x:Double,_ y:Double,_ r:Double) {
    glow(0xFFE97B,x,y,r*3.4,0.84)
    ring(0xFFF6BA,x,y,r*1.35,1.3,0.5)
    oval(0xFFFCD1,x,y,r,r)
}
func stars() {
    for _ in 0..<72 {
        let x=rnd(400),y=rnd(145),r=0.6+rnd(1.3)
        oval(ice,x,y,r,r,0.4+rnd(0.6))
    }
}
func clouds(_ y:Double,_ color:Int,_ scale:Double=1) {
    for i in -1...7 {
        let x=Double(i)*62+rnd(20), base=y+rnd(12)-6
        let r=(30+rnd(31))*scale
        box(color,x-50,base-r,100,r)
        oval(color,x,base-r*0.68,63*scale,r)
        oval(color,x+24,base-r*0.18,30*scale,r*0.37)
    }
}
func peak(_ x:Double,_ y:Double,_ width:Double,_ c:Int,_ snow:Bool) {
    poly(c,[(x-width,y+110),(x-0.18*width,y+13),(x,y),(x+width,y+110)])
    poly(0x071935,[(x,y),(x+width,y+110),(x+width*0.26,y+110),(x+width*0.08,y+35)],0.26)
    if snow {poly(0xE2F7FC,[(x-width*0.32,y+30),(x-width*0.18,y+13),(x,y),(x+width*0.24,y+26),(x+width*0.08,y+19),(x-width*0.03,y+31),(x-width*0.12,y+22)],0.88)}
}
func mountains(_ color:Int,_ snow:Bool,_ base:Double=121) {
    for i in 0...6 {peak(Double(i)*78-23,base+rnd(28)-17,109+rnd(54),color,snow)}
}
func hills(_ c:Int,_ y:Double){
    var pts:[Point]=[(-4,222)]
    let phase=rnd(5)
    for i in -1...21 {
        let x=Double(i)*20
        pts.append((x,y+sin(x/48+phase)*9+rnd(4)))
    }
    pts.append((410,222))
    poly(c,pts)
}
func pine(_ x:Double,_ y:Double,_ height:Double,_ c:Int,_ lean:Double=0,_ snow:Bool=false) {
    line(c,max(2,height/16),[(x,y),(x+lean,y-height)])
    for i in 0...2 {
        let f=Double(i)*0.20
        let top=y-height*(1-f), b=top+height*0.40, a=x+lean*(1-f), mid=a-lean*0.4
        let r=height*(0.14+f*0.18)
        poly(c,[(mid-r,b),(a,top),(mid+r,b-1)])
        if snow {line(ice,height*0.035,[(mid-r,b),(a,top),(mid+r,b-1)],0.82)}
    }
}
func forest(_ c:Int,_ y:Double,_ lean:Double=0,_ snow:Bool=false) {
    for i in 0...28 {
        let x=Double(i)*15+rnd(13)-8, h=10+rnd(30)
        pine(x,y+rnd(10),h,c,h*lean,snow)
    }
}
func cabin(_ x:Double,_ y:Double,_ s:Double,_ night:Bool=false,_ white:Bool=false){
    let wall=night ? 0x343753 : 0xFFE1A8, roof=white ? 0xE4FBFF : 0xDF5536
    g.saveGState();g.translateBy(x:x,y:y);g.scaleBy(x:s,y:s)
    box(0x5D4752,6,-52,7,22)
    poly(wall,[(-29,0),(-29,-29),(-10,-47),(27,-30),(27,0)])
    poly(0x1E243C,[(-10,-47),(27,-31),(27,0),(9,0),(9,-26)],0.46)
    poly(roof,[(-36,-28),(-10,-52),(17,-52),(35,-27),(7,-27),(-10,-44),(-29,-27)])
    box(0x233145,-8,-21,10,21)
    box(0xFFCE55,-23,-22,9,10);box(0xFFE586,13,-21,9,10)
    g.restoreGState()
}
func water(_ c:Int,_ level:Double,_ motion:Bool=false) {
    box(c,0,level,400,210-level)
    for _ in 0..<46 {
        let x=rnd(402),y=level+rnd(208-level),l=7+rnd(42)
        line(ice,1+rnd(3),[(x,y),(x+l*0.45,y-(motion ? rnd(10):0)),(x+l,y)],0.15+rnd(0.43))
    }
}
func rain(_ count:Int,_ drift:Double,_ snow:Bool=false,_ size:Double=1) {
    for _ in 0..<count {
        let x=rnd(450)-20,y=rnd(204)+10, d=(0.6+rnd(1.2))*size
        if snow {oval(0xF5FFFF,x,y,d*2,d*2,0.72+rnd(0.28))}
        else {line(0xC6FAFF,d*1.9,[(x,y),(x+drift*d,y+17*d)],0.32+rnd(0.6))}
    }
}
func bolt(_ x:Double,_ y:Double,_ scale:Double,_ color:Int=0xFCFCFD) {
    glow(0xBFADFF,x,y+58*scale,112*scale,0.56)
    g.saveGState();g.translateBy(x:x,y:y);g.scaleBy(x:scale,y:scale)
    line(color,2.4,[(1,19),(23,34),(24,49),(46,62),(52,82)],0.91)
    line(color,1.5,[(-14,69),(-42,87),(-40,97),(-58,110)],0.8)
    poly(color,[(0,0),(24,0),(-4,48),(21,42),(-34,122),(-10,65),(-33,71)])
    g.restoreGState()
}
func spectrum(_ x:Double,_ y:Double,_ r:Double,_ width:Double){
    for (i,c) in [0xFF624E,0xFF9948,0xFFE566,0x72ED9B,0x54C7FF,0xA47CE9].enumerated() {
        ring(c,x,y,r-Double(i)*width,width+0.7)
    }
}
func swirl(_ x:Double,_ y:Double,_ radius:Double,_ c:Int,_ d:Double,_ phase:Double=0){
    var path:[Point]=[]
    for i in 0...70 {
        let u=Double(i)*0.01428, a=phase+u*5.15
        let r=(0.12+u)*radius
        path.append((x+cos(a)*r,y+sin(a)*r*0.69))
    }
    line(c,d,path)
}
func breeze(_ y:Double,_ drift:Double,_ c:Int,_ n:Int) {
    for _ in 0..<n {
        let x=rnd(400)-90, h=y+rnd(157), r=35+rnd(115)
        line(c,1+rnd(2.7),[(x,h),(x+r*0.65,h+drift*0.6),(x+r,h+drift)],0.25+rnd(0.65))
    }
}


func illustrate(_ i:Int) {
    switch i {
    case 0:
        sky(0x1362B5,0x8DE4FD)
        sun(247,75,46)
        for k in 0..<12 {
            let a=Double(k)*Double.pi/6
            line(cream,3,[(247+cos(a)*67,75+sin(a)*67),(247+cos(a)*76,75+sin(a)*76)])
        }
        mountains(0x569FBD,true,140)
        hills(0x84C966,150);hills(0x2F966E,174);cabin(109,171,1.08)
        pine(59,188,82,0x13625D);pine(337,215,93,0x155868)
    case 1:
        sky(0xA1B3C5,0xE2E9DA)
        clouds(96,0x92A5BA);clouds(66,0x617795);clouds(26,0x425778)
        mountains(0x7B98A8,false,135);hills(0x345768,167)
        forest(0x243D54,192);hills(0x192F43,194)
    case 2:
        sky(0x24426B,0x57B9CD);clouds(42,0x1D325A)
        mountains(0x44829A,false,116);hills(0x1A5C71,141)
        cabin(267,161,1.16,true);pine(63,164,92,0x102F46);pine(108,186,73,0x174358)
        water(0x274670,164);rain(95,-8)
    case 3:
        sky(0x416A99,0xA2D8D6);hills(0x4F8B92,141);forest(0x315266,153,0.65)
        hills(0x203F51,170)
        for (x,r) in [(45.0,126.0),(148,80),(265,148)] {pine(x,190,r,0x123346,r*0.49)}
        breeze(20,-12,ice,23)
        for k in 0..<3 {
            let y=46+Double(k)*24, x=149+Double(k%2)*70
            let arc=CGMutablePath();arc.move(to:at((x-111,y)))
            arc.addLine(to:at((x,y)))
            arc.addCurve(to:at((x+4,y-15)),control1:at((x+26,y)),control2:at((x+18,y-25)))
            g.addPath(arc);g.setStrokeColor(ink(ice));g.setLineWidth(4);g.strokePath()
        }
    case 4,5:
        let gale=i==5
        sky(gale ? 0x214B72:0x538CCC,0xC3EBFF);mountains(0x527FA4,true)
        hills(0x96C8DE,148);forest(0x345273,151,gale ? 0.41:0,true)
        hills(0xD2F2FF,152);cabin(246,164,1.32,true,true)
        for (x,r) in [(35.0,123.0),(92,82),(347,105)] {pine(x,187,r,0x1D4261,gale ? r*0.38:0,true)}
        hills(0xF5FAFF,191)
        if gale {breeze(0,39,ice,73);rain(59,38)}
        else {rain(75,0,true,1.38)}
    case 6:
        sky(0x1D215A,0x937FBF);mountains(0x4A507E,false,136)
        clouds(50,0x474570);clouds(22,0x1F2149)
        bolt(176,23,1.26);bolt(288,47,0.72)
        hills(0x211F4B,171);forest(0x181B35,191);hills(0x14182A,185);rain(33,-7,false,0.6)
    case 7:
        sky(0x417F9B,0x92E1E0);clouds(32,0x2F576F)
        mountains(0x61999F,false,110);forest(0x194358,141)
        cabin(84,166,1.8);cabin(284,197,2.77);water(0x0C6E91,126,true)
        for k in 0..<3 {breeze(137+Double(k)*14,-8,0x4BE5FC,10)}
        box(0xFA7C2C,157,86,8,105);line(cream,4,[(155,99),(172,99),(172,168)])
        poly(0xFFE07A,[(160,61),(186,86),(160,111),(134,86)])
        line(0x2C4350,5,[(160,76),(160,88)]);oval(0x2C4350,160,96,3,3)
    case 8:
        sky(0x405866,0xF4C78D);mountains(0xAB8974,false,152)
        hills(0x6C6252,174)
        cabin(74,184,1.03,true)
        clouds(48,0x526074);clouds(23,0x2B384B)
        for j in 0...28 {
            let t=Double(j)/28, f=1-t, x=212+sin(5*t)*30, y=42+t*138, r=97*f*f+10
            oval(0x26374A,x,y,r,12);oval(0x51637B,x-r*0.11,y-3,r*0.84,8)
            line(0x8897A5,2,[(x-r*0.7,y+1),(x+r*0.44,y-6)])
        }
        for _ in 0..<38 {box(0x283544,113+rnd(180),67+rnd(109),3+rnd(6),3)}
        oval(0x5E5961,192,185,69,13)
        hills(0x333C46,196)
    case 9,24:
        sky(0x2276BC,0xBFF4F6)
        if i==24 {spectrum(203,179,161,5)}
        spectrum(203,180,i==9 ? 141:111,8)
        mountains(0x618DAD,true,151);hills(0x4D9879,164);hills(0x225C5E,187)
        pine(44,196,91,0x183F50);pine(327,184,62,0x244F53);cabin(268,185,0.87)
    case 10:
        sky(0xE64635,0xFFC653)
        sun(231,94,63)
        for j in 0..<7 {box(0xFFBD5F,125,94+Double(j)*9,211,Double(j)*0.84)}
        mountains(0xCB5835,false,147);hills(0xA43729,163);hills(0x6F2531,187)
        for u in 0...2 {
            let x=Double(53+u*27)
            line(0xFFE18A,5,(0...30).map{(x+sin(Double($0)/4)*6,53+Double($0)*3)})
        }
    case 11:
        sky(0x647D92,0xDBDDCE);mountains(0x7994A1,false)
        forest(0x577482,177)
        for n in 0..<3 {
            let y=124+Double(n)*33
            for _ in 0..<23 {oval(0xD6E4E1,rnd(440)-20,y+rnd(24),90,15,0.34)}
            pine(400-rnd(90),y+17,62+rnd(69),n==2 ? 0x26485A : 0x507080)
        }
        hills(0x315565,197);pine(68,204,120,0x274459)
        line(ice,5,[(41,145),(160,145)],0.57)
    case 12,16,17:
        let hail=i==17, sunlit=i==16
        sky(hail ? 0x1F435F : 0x4E8CAF, sunlit ? 0xFFEEAD:0xB7DADB)
        if sunlit {sun(304,85,41)}
        g.saveGState()
        if sunlit {g.translateBy(x:-114,y:0)}
        clouds(hail ? 55:36,sunlit ? 0xEDF9FF:0x406884)
        clouds(12,sunlit ? 0xAAD4E3:0x253B5B)
        g.restoreGState()
        mountains(0x6492A6,false,137)
        hills(sunlit ? 0x629D65:0x316974,158)
        forest(0x23505E,190);hills(0x1D4148,185)
        if hail {
            for _ in 0...33 {
                let x=rnd(400),y=rnd(158)+36,r=2+rnd(6)
                line(ice,r*1.7,[(x+r*2,y-r*3),(x,y)],0.27)
                oval(ice,x,y,r,r)
            }
        } else {
            if sunlit {g.clip(to:CGRect(x:0,y:0,width:234,height:208))}
            rain(sunlit ? 104:76,-4,false,sunlit ? 0.82:0.41)
        }
    case 13:
        sky(0x21508A,0x78D0EF);sun(307,60,27)
        mountains(0x487DAC,true,121);hills(0xB7EAF7,154)
        for j in 0..<6 {pine(Double(j)*81,185,31+rnd(111),0x6F9FC4,0,true)}
        for j in 0..<6 {
            g.saveGState();g.translateBy(x:171,y:98);g.rotate(by:Double(j)*Double.pi/3.0)
            line(ice,7,[(0,0),(0,72)])
            for r in [36.0,55.0] {line(ice,5,[(-13,r+13),(0,r),(13,r+13)])}
            g.restoreGState()
        }
    case 14:
        sky(0x1D918B,0xD5EF7B);sun(309,47,28)
        for _ in 0..<23 {
            let x=rnd(400)
            poly(0x06746C,[(x-18,210),(x-34,50+rnd(99)),(x+12,210)],0.48)
        }
        poly(0x00725B,[(-40,202),(91,146),(335,101),(428,118),(175,195)])
        poly(0x7DCC52,[(-10,189),(157,110),(335,101),(140,156)])
        line(0xE3F184,3,[(-2,190),(139,154),(334,103)])
        for (x,y,r) in [(194.0,83.0,43.0),(107,128,15),(289,94,11)] {
            oval(0x005D65,x,y+5,r,r);oval(0x7FEFDB,x,y,r-2,r-2)
            oval(0x289FA2,x,y-6,r*0.8,r*0.7)
            oval(cream,x-r*0.46,y-r*0.47,r*0.23,r*0.23)
            oval(cream,x+r*0.39,y+r*0.54,r*0.13,r*0.13)
        }


    case 15,20:
        sky(0x4156A6,0xFAD4D4);mountains(0x5C76AB,true,83)
        hills(0x9FD5E4,118);forest(0x253C5A,124,0,true)
        if i==15 {
            water(0x66B5D9,124)
            line(ice,4,[(343,119),(282,136),(315,156),(203,169),(268,188),(245,211)])
            line(ice,3,[(203,169),(151,157),(42,181)])
            poly(0xDBF7FE,[(0,124),(109,124),(83,137),(159,143),(0,158)])
            pine(46,125,94,0x173356,0,true)
        } else {
            hills(0xC7F3FF,135)
            poly(0x263B58,[(175,121),(205,121),(400,208),(0,208)])
            poly(0x7094B7,[(55,189),(125,151),(279,156),(352,194)])
            for j in 0...2 {let k=Double(j)*22;line(cream,4,[(191+k*0.15,131+k),(193+k*0.15,140+k)])}
            poly(0xFF5339,[(282,25),(218,132),(342,132)])
            poly(cream,[(282,48),(237,121),(324,121)])
            pine(73,132,91,0x21395C,0,true)
            for k in 0..<3 {
                g.saveGState();g.translateBy(x:282,y:95);g.rotate(by:Double(k)*Double.pi/3.0)
                line(0x264577,5,[(0,22),(0,-22)]);g.restoreGState()
            }
        }
    case 18:
        sky(0x11496E,0x1C93AC)
        for _ in 0..<140 {oval(0x91E6ED,rnd(400),rnd(208),2+rnd(7),2,0.2)}
        for j in 0...8 {
            let a=Double(j)*Double.pi*2/9
            swirl(198,107,153,0x79B9D2,25,a)
            swirl(198,107,150,j%2==0 ? ice:0xBDDFEA,11,a)
        }
        oval(0x163D60,198,107,24,16)
    case 19:
        sky(0x9C4830,0xF9B25C);sun(303,43,32)
        for k in 0...9 {
            let x=Double(k)*27
            oval(0xA04B32,x,123,71,100-x*0.23+rnd(39))
        }
        hills(0xEBA751,169);hills(0xA74E24,191)
        for n in 0..<2 {
            let x=Double(282+n*54),y=Double(74+n*35)
            line(0x562F2F,8,[(x+25,174),(x+18,y+42),(x,y)])
            for k in 0...5 {let l=Double(k)*7;line(0x562F2F,5,[(x-4,y),(x+l+11,y-13+l),(x+l+29,y-8+l)])}
        }
        breeze(8,-5,0xFFCA72,44)
    case 21:
        sky(0x682E50,0xFF8A4B)
        clouds(43,0x61364F);clouds(16,0x382842)
        mountains(0xB34C38,false,135);hills(0x782F37,179)
        bolt(255,17,1.31,0xFFFBA0);bolt(101,39,0.9,cream)
        hills(0x482536,183);pine(27,208,78,0x27192E);pine(338,188,47,0x27192E)
    case 22:
        sky(0x163854,0x69CBBA);mountains(0x356681,false,159)
        for k in 0...5 {
            let r=Double(k)
            oval(0xABCBCD,179+r*8,9+r*15,217-r*19,46-r*4)
            oval(0x1E3955,187+r*8,13+r*15,205-r*19,44-r*4)
        }
        oval(0x293853,232,103,66,21);oval(0x152941,246,116,43,18)
        bolt(121,85,0.84);hills(0x183040,175)
        cabin(264,184,0.87,true);pine(362,191,82,0x102234)
    case 23:
        sky(0x131440,0x2769A1);stars()
        for k in 0...175 {
            let x=Double(k)*2.6
            let wave=sin(x/48)+cos(x/26)
            let y=83+wave*23
            let color=k>94 ? 0xA886FF:0x4FFFD5
            for b in 0...16 {
                let t=Double(b)/16
                line(color,4,[(x-t*44,y-t*98),(x-t*44-4,y-t*98-8)],(1-t)*0.43)
            }
        }
        mountains(0x244775,true,143);hills(0x112645,185)
        pine(32,217,114,0x0C203A);pine(359,211,88,0x0C203A)
    case 25:
        sky(0x111436,0x645DAB);stars()
        for (x,y,r) in [(81.0,94.0,66.0),(204,88,141),(285,128,60),(187,49,61),(152,140,126)] {
            glow(0xFFE9A7,x,y,24)
            poly(0xF8BA82,[(x+2,y+5),(x-3,y-4),(x+r,y-r*0.56)])
            oval(cream,x,y,5,5)
        }
        mountains(0x272953,false,161);hills(0x171831,188);forest(0x0C1632,211)
    case 26:
        sky(0x173053,0x5548AE);clouds(17,0x182446)
        hills(0x171842,161);forest(0x101833,185)
        glow(0xFAB2ED,184,95,111);glow(0xFF9751,184,95,87)
        for k in 0...8 {
            let a=Double(k)*Double.pi*2/9
            g.saveGState();g.translateBy(x:184,y:95);g.rotate(by:a)
            line(0xFFE1AE,2,[(16,0),(41,9),(56,-2),(56,12),(67+rnd(14),4)])
            g.restoreGState()
        }
        ring(0xF99B40,184,95,40,9);oval(cream,184,95,34,34)
        cabin(319,183,1.3,true)
    case 27:
        sky(0x346DBE,0x98DDF3)
        sun(200,100,23)
        for (j,c) in [0xFFA383,0xFFF3B3,ice,0xA7BEFD].enumerated() {
            ring(c,200,100,71+Double(j)*3,5,0.76)
        }
        glow(cream,126,100,27);glow(cream,274,100,27)
        peak(22,107,179,0x506791,true);peak(373,137,165,0x617AA4,true)
        hills(0x2F5872,191);forest(0x193B55,212)
    case 28:
        sky(0x110F32,0x3E4570);stars()
        for (x,y,s) in [(108.0,47.0,0.68),(200,20,1.1),(274,47,0.76)] {
            glow(0xF22465,x,y+34,80,0.67)
            for _ in 0..<16 {
                let b=x+rnd(36)-18
                line(0xFD4B77,2,[(b+rnd(17)-9,y+rnd(26)),(b,y+36*s),(x,y+69*s),(b,y+92*s),(x+rnd(78)-39,y+119*s)],0.8)
            }
            line(0xFFDBD4,3,[(x,y+19),(x+5,y+47*s),(x,y+70*s)])
        }
        g.saveGState();g.translateBy(x:0,y:208);g.scaleBy(x:1,y:-1)
        clouds(40,0x8B6AA3);clouds(28,0x292843);g.restoreGState()
    default:
        sky(0x4B455D,0xFF8650)
        glow(0xFA5725,199,115,91)
        for j in 0...6 {
            let y=94-Double(j)*13,r=16+Double(j)*11
            oval(0x423D4D,202+rnd(20),y,r,34)
            oval(0x2E3041,186+rnd(15),y-6,r,37)
        }
        for _ in 0...48 {
            let x=200+rnd(156)-78,y=22+rnd(73)
            line(0x302E41,3,[(x,y),(x-2,y+4)])
        }
        for _ in 0...23 {
            let x=209+rnd(122)-61,y=40+rnd(64)
            line(0xFF7836,3,[(x,y),(x+1,y-4)])
        }
        poly(0x38263A,[(-6,210),(107,167),(171,99),(228,99),(321,176),(412,216)])
        poly(0xFA5124,[(137,144),(172,98),(230,97),(282,156),(211,117),(186,137),(195,110)])
        line(0xFFDC67,4,[(163,101),(233,101)]);hills(0x251A2C,189)
    }
}
// Block-aligned, power-of-two sheet for the headset texture compressor.
box(0x0C1925,0,0,Double(w),Double(h))
for i in 0..<30 {
    g.saveGState()
    g.translateBy(x:Double(i%4)*512,y:Double(i/4)*256)
    g.scaleBy(x:512.0/400,y:256.0/208)
    g.clip(to:CGRect(x:0,y:0,width:400,height:208))
    illustrate(i)
    g.restoreGState()
}
let file=URL(fileURLWithPath:"Assets/Tempest/Resources/WeatherGuide.png")
let dest=CGImageDestinationCreateWithURL(file as CFURL,"public.png" as CFString,1,nil)!
CGImageDestinationAddImage(dest,g.makeImage()!,nil)
precondition(CGImageDestinationFinalize(dest))
