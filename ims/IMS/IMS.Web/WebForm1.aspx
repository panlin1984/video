<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="WebForm1.aspx.cs" Inherits="IMS.Web.WebForm1" ResponseEncoding="UTF-8" %>
<!DOCTYPE html>
<html>
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width, initial-scale=1.0">
<title>培训视频播放</title>
<link rel="stylesheet" href="Content/plyr.css">
<script src="Scripts/jquery.min.js"></script>
<script src="Scripts/hls.min.js"></script>
<script src="Scripts/plyr.min.js"></script>
<style>
*{margin:0;padding:0;box-sizing:border-box}
body{background:#0c0c14;font-family:'Segoe UI',-apple-system,sans-serif;color:#e0e0e0;min-height:100vh}
.player-page{display:flex;flex-direction:column;min-height:100vh}
.topbar{display:flex;align-items:center;gap:12px;padding:8px 24px;background:rgba(15,15,28,0.9);border-bottom:1px solid rgba(255,255,255,0.06);height:48px}
.topbar-logo{font-weight:700;font-size:16px;color:#818cf8}
.main-area{flex:1;display:flex;align-items:center;justify-content:center;padding:16px}
.video-wrap{width:100%;max-width:1000px;border-radius:10px;overflow:hidden;box-shadow:0 8px 40px rgba(0,0,0,0.5);background:#000}
/* Plyr dark theme */
.plyr{--plyr-color-main:#6366f1;height:auto;aspect-ratio:16/9}
.plyr__video-wrapper{background:#000}
.plyr__control--overlaid{background:rgba(99,102,241,0.85)!important}
.plyr--video .plyr__controls{background:linear-gradient(transparent,rgba(0,0,0,0.8))!important;padding-top:40px!important}
.plyr__menu__container .plyr__control{color:#ccc!important}
.plyr__menu__container .plyr__control[aria-checked=true]{color:#a5b4fc!important}
.info-row{display:flex;justify-content:space-between;align-items:center;padding:12px 20px;max-width:1000px;width:100%;margin:0 auto;display:none}
.info-title{font-weight:600;font-size:15px;color:#f0f0f5}
.info-meta{font-size:12px;color:#888}
.state-box{text-align:center;padding:60px 20px;font-size:14px;max-width:1000px;width:100%;margin:0 auto}
.state-box h2{font-size:18px;color:#f0f0f5;margin-bottom:8px}
.state-box p{font-size:13px;color:#888;line-height:1.6}
.state-box.error h2{color:#ef4444}
</style>
</head>
<body>

<script>
var VIDEO = <%= VideoJson %>;
var TOKEN = '<%= PlayToken %>';

// XHR interceptor
(function(){var o=XMLHttpRequest.prototype.open;XMLHttpRequest.prototype.open=function(m,u){
  if(TOKEN&&typeof u==='string'&&(u.indexOf('/hls/')>=0||u.indexOf('.m3u8')>=0||u.indexOf('.ts')>=0)&&u.indexOf('token=')<0){
    u+=(u.indexOf('?')>=0?'&':'?')+'token='+TOKEN;arguments[1]=u;
  }return o.apply(this,arguments);}})();
</script>

<div class="player-page">
  <div class="topbar"><span class="topbar-logo">IMS 培训视频播放</span></div>
  <div class="main-area">
    <div class="video-wrap" id="videoWrap" style="display:none">
      <video id="player" crossorigin="anonymous"></video>
    </div>
    <div class="state-box" id="stateBox">
      <h2>正在加载...</h2><p><%= LoadingMessage %></p>
    </div>
  </div>
  <div class="info-row" id="infoRow">
    <span class="info-title" id="infoTitle"></span>
    <span class="info-meta" id="infoMeta"></span>
  </div>
</div>

<script>
var plyr = null, hls = null;

$(function(){
  if(!VIDEO){ showError('缺少参数','请在URL中提供 ?id=视频GUID'); return; }
  if(VIDEO.error){ showError('出错了',VIDEO.error); return; }

  $('#infoTitle').text(VIDEO.Title||'');
  $('#infoMeta').text((VIDEO.Status||'')+' · '+fmtViews(VIDEO.ViewCount)+' 次观看 · '+(VIDEO.Uploader||''));
  $('#infoRow').show();

  if(VIDEO.PlayUrl){
    $('#stateBox').hide();
    $('#videoWrap').show();
    initPlayer(VIDEO.PlayUrl);
  }else{
    var m={Pending:'等待转码',Transcoding:'正在转码',Ready:'就绪',Failed:'转码失败'};
    showError(m[VIDEO.Status]||VIDEO.Status, VIDEO.Message||'视频暂不可播放');
  }
});

function initPlayer(url){
  var video = document.getElementById('player');
  var hlsQualities = []; // { height, label, levelIndex }

  if(Hls.isSupported()){
    hls = new Hls({enableWorker:false,lowLatencyMode:false,autoStartLoad:true});
    hls.loadSource(url);
    hls.attachMedia(video);

    hls.on(Hls.Events.MANIFEST_PARSED,function(){
      // Collect unique quality levels from hls.js
      var seen = {};
      hlsQualities = [];
      if(hls.levels){
        for(var i=0;i<hls.levels.length;i++){
          var h = hls.levels[i].height;
          var label = h>=1080?'1080p':h>=720?'720p':'360p';
          if(!seen[label]){ seen[label]=true; hlsQualities.push({height:h,label:label,index:i}); }
        }
      }

      // Build quality options: [0=Auto, heights...]
      var qOptions = [0]; // 0 = Auto
      var qLabels = {'0':'自动'};
      for(var j=0;j<hlsQualities.length;j++){
        qOptions.push(hlsQualities[j].height);
        qLabels[hlsQualities[j].height]=hlsQualities[j].label;
      }

      plyr = new Plyr(video,{
        controls:['play-large','play','progress','current-time','mute','volume','settings','fullscreen'],
        settings:['quality','speed'],
        quality:{default:0,options:qOptions,forced:true,onChange:function(q){
          if(q===0){ hls.currentLevel = -1; } // Auto
          else {
            for(var k=0;k<hlsQualities.length;k++){
              if(hlsQualities[k].height===q){ hls.currentLevel = hlsQualities[k].index; break; }
            }
          }
        }},
        i18n:{qualityLabel:qLabels,speed:'倍速'}
      });

      video.play();
    });

    hls.on(Hls.Events.ERROR,function(e,d){
      if(d.fatal){showError('播放失败',d.type+': '+d.details);}
    });
  }else if(video.canPlayType('application/vnd.apple.mpegurl')){
    video.src=url;
    plyr=new Plyr(video,{controls:['play-large','play','progress','current-time','mute','volume','settings','fullscreen']});
    video.play();
  }
}

function fmtViews(n){if(!n)return'0';if(n>=10000)return(n/10000).toFixed(1)+'万';return n.toString();}
function showError(t,m){$('#stateBox').addClass('error').html('<h2>'+t+'</h2><p>'+m+'</p>').show();$('#videoWrap').hide();}
</script>
</body>
</html>
