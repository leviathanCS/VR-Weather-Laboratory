// Turn the optional -tempestCheck -recordLever capture into a local QA clip.
// swift Verification/ReleasePreview.swift <LeverCheck directory> <output.mp4>
import Foundation
import AVFoundation
import CoreGraphics
import CoreVideo
import ImageIO

guard CommandLine.arguments.count==3 else {fatalError("Supply the capture folder and the output path.")}
let root=URL(fileURLWithPath:CommandLine.arguments[1],isDirectory:true)
let output=URL(fileURLWithPath:CommandLine.arguments[2])
let video=root.appendingPathComponent("Silent-"+UUID().uuidString+".mov")
let wav=root.appendingPathComponent("release.wav")
let count=192, fps:Int32=30
func frame(_ index:Int)->CGImage {
    let path=root.appendingPathComponent(String(format:"%03d.jpg",index))
    let source=CGImageSourceCreateWithURL(path as CFURL,nil)!
    return CGImageSourceCreateImageAtIndex(source,0,nil)!
}
let first=frame(0)
let width=first.width,height=first.height
let writer=try AVAssetWriter(url:video,fileType:.mov)
let videoSettings:[String:Any]=[
    AVVideoCodecKey:AVVideoCodecType.h264,
    AVVideoWidthKey:width,AVVideoHeightKey:height,
    AVVideoCompressionPropertiesKey:[AVVideoAverageBitRateKey:8_500_000,AVVideoMaxKeyFrameIntervalKey:30]
]
let source=AVAssetWriterInput(mediaType:.video,outputSettings:videoSettings)
let pixelSpec:[String:Any]=[
    kCVPixelBufferPixelFormatTypeKey as String:kCVPixelFormatType_32BGRA,
    kCVPixelBufferWidthKey as String:width,kCVPixelBufferHeightKey as String:height,
    kCVPixelBufferCGImageCompatibilityKey as String:true,
    kCVPixelBufferCGBitmapContextCompatibilityKey as String:true
]
let adapter=AVAssetWriterInputPixelBufferAdaptor(assetWriterInput:source,sourcePixelBufferAttributes:pixelSpec)
writer.add(source)
guard writer.startWriting() else {fatalError(writer.error!.localizedDescription)}
writer.startSession(atSourceTime:.zero)
let space=CGColorSpace(name:CGColorSpace.sRGB)!
let deadline=Date().addingTimeInterval(115)
for i in 0..<count {
    autoreleasepool {
        let photo=frame(i)
        precondition(photo.width==width && photo.height==height)
        while !source.isReadyForMoreMediaData {
            if writer.status != .writing || Date() > deadline {fatalError("Encoder stalled")}
            Thread.sleep(forTimeInterval:0.002)
        }
        var pixel:CVPixelBuffer?
        precondition(CVPixelBufferPoolCreatePixelBuffer(nil,adapter.pixelBufferPool!,&pixel)==kCVReturnSuccess)
        let buffer=pixel!
        CVPixelBufferLockBaseAddress(buffer,[])
        let flags=CGImageAlphaInfo.premultipliedFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue
        let context=CGContext(data:CVPixelBufferGetBaseAddress(buffer),width:width,height:height,
            bitsPerComponent:8,bytesPerRow:CVPixelBufferGetBytesPerRow(buffer),space:space,bitmapInfo:flags)!
        context.draw(photo,in:CGRect(x:0,y:0,width:width,height:height))
        CVPixelBufferUnlockBaseAddress(buffer,[])
        precondition(adapter.append(buffer,withPresentationTime:CMTime(value:Int64(i),timescale:fps)))
    }
}
source.markAsFinished()
let fence=DispatchSemaphore(value:0)
writer.finishWriting{fence.signal()}
guard fence.wait(timeout:.now()+90) == .success && writer.status == .completed else { fatalError("Video encoding failed") }
let scene=AVMutableComposition()
let duration=CMTime(value:Int64(count),timescale:fps)
for (kind,path) in [(AVMediaType.video,video),(AVMediaType.audio,wav)] {
    let item=AVURLAsset(url:path)
    let target=scene.addMutableTrack(withMediaType:kind,preferredTrackID:kCMPersistentTrackID_Invalid)!
    try target.insertTimeRange(CMTimeRange(start:.zero,duration:duration),of:item.tracks(withMediaType:kind)[0],at:.zero)
}
let encode=AVAssetExportSession(asset:scene,presetName:AVAssetExportPresetHighestQuality)!
encode.outputURL=output
encode.outputFileType = .mp4
encode.shouldOptimizeForNetworkUse=true
encode.exportAsynchronously{fence.signal()}
guard fence.wait(timeout:.now()+90) == .success && encode.status == .completed else {fatalError(encode.error?.localizedDescription ?? "Mux failed")}
let check=AVURLAsset(url:output)
precondition(check.tracks(withMediaType:.video).count==1 && check.tracks(withMediaType:.audio).count==1)
precondition(abs(check.duration.seconds-duration.seconds)<0.06)
print("QA preview",width,height,check.duration.seconds,"seconds, video and audio verified.")
