// TEMP: writes down what covers the game and closes the test ad by its own close button. Not for the game's branch.
#import <AVFoundation/AVFoundation.h>
#import <UIKit/UIKit.h>
#import <WebKit/WebKit.h>
#include <string>

static CFAbsoluteTime began; static std::string last; static int up;
static void Note(NSString *what)
{
    NSString *line = [NSString stringWithFormat:@"%6.1f %@\n", CFAbsoluteTimeGetCurrent() - began, what];
    NSString *path = [NSSearchPathForDirectoriesInDomains(NSDocumentDirectory, NSUserDomainMask, YES).firstObject stringByAppendingPathComponent:@"adsim.txt"];
    if (![[NSFileManager defaultManager] fileExistsAtPath:path]) [[NSData data] writeToFile:path atomically:NO];
    NSFileHandle *f = [NSFileHandle fileHandleForWritingAtPath:path];
    [f seekToEndOfFile]; [f writeData:[line dataUsingEncoding:NSUTF8StringEncoding]]; [f closeFile];
}

static void Buttons(UIView *v, NSMutableArray *into)
{
    NSString *label = [NSString stringWithFormat:@"%@ %@", v.accessibilityLabel ?: @"", v.accessibilityIdentifier ?: @""];
    BOOL closes = [label rangeOfString:@"close" options:NSCaseInsensitiveSearch].location != NSNotFound || [NSStringFromClass(v.class) rangeOfString:@"Close"].location != NSNotFound;
    if ([v isKindOfClass:UIControl.class] || closes) [into addObject:@[v, label, @(closes)]];
    for (UIView *s in v.subviews) Buttons(s, into);
}

static void Pages(UIView *v, int depth)
{
    if (!v.hidden && depth < 3) Note([NSString stringWithFormat:@"view %*s%@ %@ alpha %.1f", depth * 2, "", NSStringFromClass(v.class), NSStringFromCGRect(v.frame), v.alpha]);
    if ([v isKindOfClass:WKWebView.class])
    {
        static int shot; int n = ++shot;
        [(WKWebView *)v evaluateJavaScript:@"JSON.stringify({f:[...document.querySelectorAll('iframe')].map(f=>{let d='';try{d=(f.contentDocument.body.innerHTML||'').slice(0,400)}catch(e){d='x '+e.name}let r=f.getBoundingClientRect();return [r.width,r.height,getComputedStyle(f).display,getComputedStyle(f).visibility,(f.src||'').slice(0,80),d]}),r:performance.getEntriesByType('resource').map(r=>r.name.split('?')[0].slice(0,90)+' '+Math.round(r.duration)).slice(0,30),v:document.querySelectorAll('video').length,c:document.querySelectorAll('canvas').length,h:document.documentElement.outerHTML.length,vis:document.visibilityState,w:innerWidth+'x'+innerHeight,url:location.href.slice(0,80)})" completionHandler:^(id r, NSError *e) { Note([NSString stringWithFormat:@"page: %@ %@", r, e ? e.localizedDescription : @""]); }];
        [(WKWebView *)v takeSnapshotWithConfiguration:nil completionHandler:^(UIImage *image, NSError *e) {
            NSString *dir = NSSearchPathForDirectoriesInDomains(NSDocumentDirectory, NSUserDomainMask, YES).firstObject;
            BOOL ok = [UIImageJPEGRepresentation(image, .35) writeToFile:[dir stringByAppendingPathComponent:[NSString stringWithFormat:@"snap%d.jpg", n]] atomically:YES];
            Note([NSString stringWithFormat:@"snapshot %d saved %d %@", n, ok, e ? e.localizedDescription : @""]);
        }];
    }
    for (UIView *s in v.subviews) Pages(s, depth + 1);
}

extern "C" void MaedaTempNote(const char *what) { Note([NSString stringWithUTF8String:what]); }

extern "C" void MaedaTempControl(void)
{
    UIWindow *win = nil;
    for (UIScene *scene in UIApplication.sharedApplication.connectedScenes)
        if ([scene isKindOfClass:UIWindowScene.class]) for (UIWindow *w in ((UIWindowScene *)scene).windows) if (w.rootViewController) win = w;
    WKWebView *web = [[WKWebView alloc] initWithFrame:win.bounds];
    [win addSubview:web];
    [web loadHTMLString:@"<body style='background:#c00;color:#fff;font:60px sans-serif'>control page <img src='https://www.google.com/images/branding/googlelogo/1x/googlelogo_color_272x92dp.png'></body>" baseURL:nil];
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, 4 * NSEC_PER_SEC), dispatch_get_main_queue(), ^{ Note(@"CONTROL UP"); Pages(web, 0); });
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, 30 * NSEC_PER_SEC), dispatch_get_main_queue(), ^{ [web removeFromSuperview]; Note(@"control gone"); });
}

extern "C" void MaedaTempWatch(void)
{
    began = CFAbsoluteTimeGetCurrent();
    Note(@"watching");
    [NSTimer scheduledTimerWithTimeInterval:1 repeats:YES block:^(NSTimer *t) {
        UIViewController *top = nil; UIWindow *win = nil;
        for (UIScene *scene in UIApplication.sharedApplication.connectedScenes)
            if ([scene isKindOfClass:UIWindowScene.class])
                for (UIWindow *w in ((UIWindowScene *)scene).windows)
                    if (w.rootViewController.presentedViewController) { win = w; top = w.rootViewController.presentedViewController; }
        while (top.presentedViewController) top = top.presentedViewController;
        AVAudioSession *s = AVAudioSession.sharedInstance;
        NSString *now = [NSString stringWithFormat:@"on top: %@, sound category: %@", top ? NSStringFromClass(top.class) : @"the game", s.category];
        if (last != now.UTF8String) { Note(now); last = now.UTF8String; }
        if (!top) { up = 0; return; }
        up++;
        if (up == 3) Note([NSString stringWithFormat:@"AD UP, size %@", NSStringFromCGRect(top.view.bounds)]);
        
        if (up >= 36 && up % 6 == 3)
        {
            NSMutableArray *all = [NSMutableArray array]; Buttons(top.view, all);
            BOOL pressed = NO;
            for (NSArray *b in all)
            {
                Note([NSString stringWithFormat:@"button %@ [%@] closes %@", NSStringFromClass([b[0] class]), b[1], b[2]]);
                if (!pressed && [b[2] boolValue])
                {
                    if ([b[0] isKindOfClass:UIControl.class]) { [(UIControl *)b[0] sendActionsForControlEvents:UIControlEventTouchUpInside]; pressed = YES; }
                    else pressed = [(UIView *)b[0] accessibilityActivate];
                    Note([NSString stringWithFormat:@"close pressed: %d", pressed]);
                }
            }
            if (up >= 64) { Note(@"closing it from outside"); [top dismissViewControllerAnimated:YES completion:nil]; }
        }
    }];
}

extern "C" void MaedaTempUrl(const char *link)
{
    NSURL *u = [NSURL URLWithString:[NSString stringWithUTF8String:link]];
    NSURLComponents *c = u ? [NSURLComponents componentsWithURL:u resolvingAgainstBaseURL:NO] : nil;
    Note([NSString stringWithFormat:@"URL accepted by iOS: %d, scheme %@, to %@, %lu letters", u != nil, u.scheme, c.path, (unsigned long)strlen(link)]);
    for (NSURLQueryItem *q in c.queryItems) Note([NSString stringWithFormat:@"URL %@ = <<%@>>", q.name, q.value]);
    Note([NSString stringWithFormat:@"a mail app on this simulator: %d", [UIApplication.sharedApplication canOpenURL:[NSURL URLWithString:@"mailto:a@b.c"]]]);
}
