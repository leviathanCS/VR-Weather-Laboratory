// Original ice-fern mask for the observation window. Run in the project root on macOS.
// swift Verification/Rime.swift
import CoreGraphics
import Foundation
import ImageIO

let w=2048, h=1024
let g=CGContext(data:nil,width:w,height:h,bitsPerComponent:8,bytesPerRow:w,
                space:CGColorSpaceCreateDeviceGray(),bitmapInfo:CGImageAlphaInfo.none.rawValue)!
g.scaleBy(x:1,y:Double(h)/800)
g.setFillColor(gray:0,alpha:1)
g.fill(CGRect(x:0,y:0,width:w,height:800))
g.setLineCap(.round)
g.setLineJoin(.round)
g.setBlendMode(.lighten)
var state:UInt64=75119
func rnd(_ amount:Double=1)->Double {
    state=state &* 6364136223846793005 &+ 1442695040888963407
    return amount*Double(state>>40)/16777216.0
}
func stem(_ x:Double,_ y:Double,_ dir:Double,_ length:Double,_ order:Int,_ light:Double) {
    var a=x, b=y, theta=dir
    let taper=rnd(0.35)+0.68
    let n=order==2 ? 11 : order==1 ? 7 : 2
    let stride=length/Double(n)
    let bend=0.11-rnd(0.22)
    let width=max(0.55,(1.2+length/78)*taper)
    for i in 0..<n {
        theta+=bend+rnd(0.11)-0.055
        let u=a+cos(theta)*stride,v=b+sin(theta)*stride
        let k=1-Double(i)/Double(n)
        if order>0 {
            for sign in [-1.0,1.0] {
                let tilt=theta+sign*(.pi/3*(0.68+rnd(0.35)))
                let scale=(0.12+0.38*k)*(0.42+rnd(0.65))
                if rnd(1)<0.89 {
                    stem(u,v,tilt,length*scale,order-1,light*(0.54+rnd(0.47)))
                }
            }
        }
        g.setLineWidth(width*(0.39+0.61*k))
        g.setStrokeColor(gray:light,alpha:1)
        g.move(to:CGPoint(x:a,y:b));g.addLine(to:CGPoint(x:u,y:v));g.strokePath()
        a=u;b=v
    }
}
for side in 0...3 {
    g.saveGState()
    let len:Double=side<2 ? 2048:800
    if side==1 {g.translateBy(x:2048,y:800);g.rotate(by:.pi)}
    if side==2 {g.translateBy(x:0,y:800);g.rotate(by: -.pi/2)}
    if side==3 {g.translateBy(x:2048,y:0);g.rotate(by:.pi/2)}
    for i in 0..<Int(len/8) {
        let x=Double(i)*8+rnd(8)
        let corner=1-min(1,min(x,len-x)/220)
        let swell=0.59+corner*0.49+sin(x/157+Double(side))*0.16
        let span=(18+rnd(53)+(i%6==0 ? 93 : 0))*swell
        stem(x,rnd(18)-6,.pi/2+0.77-rnd(1.54),span,i%6==0 ? 2:1,0.51+rnd(0.49))
    }
    for _ in 0..<1750 {
        let x=rnd(len),d=pow(rnd(),2)
        let y=5+d*(130+cos(x*0.021)*26)
        let r=0.7+rnd(2)
        g.setFillColor(gray:(0.54+rnd(0.44))*(1-d),alpha:1)
        g.fillEllipse(in:CGRect(x:x,y:y,width:r,height:r))
    }
    g.restoreGState()
}
let file=URL(fileURLWithPath:"Assets/Tempest/Resources/Rime.png")
let dest=CGImageDestinationCreateWithURL(file as CFURL,"public.png" as CFString,1,nil)!
CGImageDestinationAddImage(dest,g.makeImage()!,nil)
precondition(CGImageDestinationFinalize(dest))
