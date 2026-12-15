import UIKit
import Capacitor
import AVFoundation

@UIApplicationMain
class AppDelegate: UIResponder, UIApplicationDelegate {

    var window: UIWindow?

    func application(_ application: UIApplication, didFinishLaunchingWithOptions launchOptions: [UIApplication.LaunchOptionsKey: Any]?) -> Bool {
        // Play the game's own audio through the playback session so music and
        // effects are audible with the ringer switch on silent, which is how a
        // game is expected to behave. Without this the web view follows the
        // silent switch and the whole game looks muted.
        try? AVAudioSession.sharedInstance().setCategory(.playback, mode: .default)
        try? AVAudioSession.sharedInstance().setActive(true)
        return true
    }

    func applicationWillResignActive(_ application: UIApplication) {
        // Sent when the application is about to move from active to inactive state. This can occur for certain types of temporary interruptions (such as an incoming phone call or SMS message) or when the user quits the application and it begins the transition to the background state.
        // Use this method to pause ongoing tasks, disable timers, and invalidate graphics rendering callbacks. Games should use this method to pause the game.
    }

    func applicationDidEnterBackground(_ application: UIApplication) {
        // Use this method to release shared resources, save user data, invalidate timers, and store enough application state information to restore your application to its current state in case it is terminated later.
        // If your application supports background execution, this method is called instead of applicationWillTerminate: when the user quits.
    }

    func applicationWillEnterForeground(_ application: UIApplication) {
        // Called as part of the transition from the background to the active state; here you can undo many of the changes made on entering the background.
    }

    func applicationDidBecomeActive(_ application: UIApplication) {
        // Restart any tasks that were paused (or not yet started) while the application was inactive. If the application was previously in the background, optionally refresh the user interface.
    }

    func applicationWillTerminate(_ application: UIApplication) {
        // Called when the application is about to terminate. Save data if appropriate. See also applicationDidEnterBackground:.
    }

    func application(_ application: UIApplication,
                     configurationForConnecting connectingSceneSession: UISceneSession,
                     options: UIScene.ConnectionOptions) -> UISceneConfiguration {
        let config = UISceneConfiguration(name: "Default Configuration",
                                          sessionRole: connectingSceneSession.role)
        config.delegateClass = SceneDelegate.self
        return config
    }
}

import WebKit

final class CartViewController: CAPBridgeViewController {
    override func capacitorDidLoad() {
        super.capacitorDidLoad()
        webView?.configuration.userContentController.add(CartMessages(), name: "cart")
    }
}

final class CartMessages: NSObject, WKScriptMessageHandler {
    private let key = "cart.progress.v1"
    private let store = NSUbiquitousKeyValueStore.default
    private weak var page: WKWebView?
    private var active = false

    func userContentController(_ controller: WKUserContentController, didReceive message: WKScriptMessage) {
        guard message.frameInfo.isMainFrame,
              message.frameInfo.securityOrigin.protocol == "capacitor",
              message.frameInfo.securityOrigin.host == "localhost",
              let body = message.body as? [String: Any] else { return }
        if let style = body["style"] as? String {
            if style == "burnt" {
                UINotificationFeedbackGenerator().notificationOccurred(.warning)
            } else {
                UIImpactFeedbackGenerator(style: style == "ready" ? .light : .medium).impactOccurred()
            }
            return
        }
        guard let local = body["progress"] as? [String: Any] else { return }
        page = message.webView
        if !active {
            active = true
            NotificationCenter.default.addObserver(self, selector: #selector(changed), name: NSUbiquitousKeyValueStore.didChangeExternallyNotification, object: store)
            store.synchronize()
        }
        var merged = local
        if let remote = store.dictionary(forKey: key) {
            for field in ["day","best"] {
                merged[field] = max(local[field] as? Int ?? 0,remote[field] as? Int ?? 0)
            }
            for field in ["stars","seen"] {
                var values = local[field] as? [Int] ?? []
                let others = remote[field] as? [Int] ?? []
                for i in values.indices where i < others.count { values[i] = max(values[i],others[i]) }
                merged[field] = values
            }
            let ranks = local["perks"] as? [String:Int] ?? [:]
            merged["perks"] = ranks.merging(remote["perks"] as? [String:Int] ?? [:]) { max($0,$1) }
            if !(merged as NSDictionary).isEqual(to: local) { deliver(merged) }
            if (merged as NSDictionary).isEqual(to: remote) { return }
        }
        store.set(merged, forKey: key)
    }

    @objc private func changed(_ notification: Notification) {
        DispatchQueue.main.async { [weak self] in
            guard let self = self, let remote = self.store.dictionary(forKey: self.key) else { return }
            self.deliver(remote)
        }
    }
    private func deliver(_ progress: [String: Any]) {
        page?.callAsyncJavaScript("window.dispatchEvent(new CustomEvent('cartProgress',{detail:progress}))", arguments: ["progress":progress], in: nil, in: .page, completionHandler: nil)
    }
}
