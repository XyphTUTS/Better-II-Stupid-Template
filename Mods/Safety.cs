
using GorillaLocomotion;
using StupidTemplate.Classes;
using StupidTemplate.Notifications;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using static StupidTemplate.Classes.RigManager;
using static StupidTemplate.Menu.Main;

namespace StupidTemplate.Mods
{
    public class Safety
    {
        public static VRRig reportRig;

        public static void AntiReport(System.Action<VRRig, Vector3> onReport)
        {
            if (!NetworkSystem.Instance.InRoom)
                return;

            if (reportRig != null)
            {
                onReport?.Invoke(reportRig, reportRig.transform.position);
                reportRig = null;
                return;
            }

            foreach (GorillaPlayerScoreboardLine line in
                GorillaScoreboardTotalUpdater.allScoreboardLines)
            {
                if (line == null || line.linePlayer != NetworkSystem.Instance.LocalPlayer)
                    continue;

                if (line.reportButton == null)
                    continue;

                Transform report = line.reportButton.gameObject.transform;

                foreach (VRRig vrrig in GetAllVRigs())
                {
                    if (vrrig == null || vrrig.isLocal)
                        continue;

                    float D1 = Vector3.Distance(
                        vrrig.rightHandTransform.position,
                        report.position
                    );

                    float D2 = Vector3.Distance(
                        vrrig.leftHandTransform.position,
                        report.position
                    );

                    if (D1 < 0.35f || D2 < 0.35f)
                    {
                        onReport?.Invoke(vrrig, report.position);
                    }
                }
            }
        }

        public static float antiReportDelay;

        public static void AntiReportDisconnect()
        {
            AntiReport((vrrig, position) =>
            {
                if (!(Time.time > antiReportDelay))
                    return;

                antiReportDelay = Time.time + 1f;

                string playerName = GetPlayerFromVRRig(vrrig)?.NickName
                    ?? "Unknown Player";

                NetworkSystem.Instance.ReturnToSinglePlayer();

                NotifiLib.SendNotification(
                    "<color=grey>[</color>" +
                    "<color=purple>ANTI-REPORT</color>" +
                    "<color=grey>]</color> " +
                    playerName +
                    " may be attempting to report you. Disconnected."
                );
            });
        }
    }
}
