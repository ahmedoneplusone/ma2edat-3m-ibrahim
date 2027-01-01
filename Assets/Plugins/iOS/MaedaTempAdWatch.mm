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
    if (!v.hidden && depth < 9) Note([NSString stringWithFormat:@"view %*s%@ %@ alpha %.1f", depth * 2, "", NSStringFromClass(v.class), NSStringFromCGRect(v.frame), v.alpha]);
    if ([v isKindOfClass:WKWebView.class])
        [(WKWebView *)v evaluateJavaScript:@"document.readyState+' | images '+document.images.length+' | '+[...document.images].map(i=>i.complete+':'+i.naturalWidth+'x'+i.naturalHeight).join(',')+' | frames '+document.querySelectorAll('iframe').length+' | text '+document.body.innerText.slice(0,200)" completionHandler:^(id r, NSError *e) { Note([NSString stringWithFormat:@"page: %@ %@", r, e ? e.localizedDescription : @""]); }];
    for (UIView *s in v.subviews) Pages(s, depth + 1);
}

extern "C" void MaedaTempNote(const char *what) { Note([NSString stringWithUTF8String:what]); }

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
        if (up == 10 || up == 40) Pages(top.view, 0);
        if (up >= 80 && up % 6 == 3)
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
            if (up >= 98) { Note(@"closing it from outside"); [top dismissViewControllerAnimated:YES completion:nil]; }
        }
    }];
}
