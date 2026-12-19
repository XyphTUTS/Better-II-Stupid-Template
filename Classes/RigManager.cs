
using HarmonyLib;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using System.Linq;

namespace StupidTemplate.Classes
{
    public class RigManager
    {
        public static VRRig GetVRRigFromPlayer(Player p)
        {
            if (p == null || GorillaGameManager.instance == null)
                return null;

            return GorillaGameManager.instance.FindPlayerVRRig(p);
        }

        public static VRRig[] GetAllVRigs()
        {
            return Object.FindObjectsOfType<VRRig>();
        }

        public static VRRig GetRandomVRRig(bool includeSelf)
        {
            VRRig[] rigs = GetAllVRigs()
                .Where(r => r != null && (includeSelf || r != VRRig.LocalRig))
                .ToArray();

            if (rigs.Length == 0)
                return null;

            return rigs[Random.Range(0, rigs.Length)];
        }

        public static VRRig GetClosestVRRig()
        {
            if (GorillaTagger.Instance == null ||
                GorillaTagger.Instance.bodyCollider == null)
                return null;

            Vector3 position =
                GorillaTagger.Instance.bodyCollider.transform.position;

            VRRig closestRig = null;
            float closestDistance = float.MaxValue;

            foreach (VRRig rig in GetAllVRigs())
            {
                if (rig == null || rig == VRRig.LocalRig)
                    continue;

                float distance = Vector3.Distance(
                    position,
                    rig.transform.position
                );

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestRig = rig;
                }
            }

            return closestRig;
        }

        public static PhotonView GetPhotonViewFromVRRig(VRRig rig)
        {
            if (rig == null)
                return null;

            return (PhotonView)Traverse.Create(rig)
                .Field("photonView")
                .GetValue();
        }

        public static Player GetRandomPlayer(bool includeSelf)
        {
            Player[] players = includeSelf
                ? PhotonNetwork.PlayerList
                : PhotonNetwork.PlayerListOthers;

            if (players == null || players.Length == 0)
                return null;

            return players[Random.Range(0, players.Length)];
        }

        public static Player GetPlayerFromVRRig(VRRig rig)
        {
            PhotonView view = GetPhotonViewFromVRRig(rig);

            if (view == null)
                return null;

            return view.Owner;
        }

        public static Player GetPlayerFromID(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;

            foreach (Player target in PhotonNetwork.PlayerList)
            {
                if (target.UserId == id)
                    return target;
            }

            return null;
        }

        public static Color GetPlayerColor(VRRig rig)
        {
            if (rig == null)
                return Color.white;

            switch (rig.setMatIndex)
            {
                case 1:
                    return Color.red;

                case 2:
                case 11:
                    return new Color32(255, 128, 0, 255);

                case 3:
                case 7:
                    return Color.blue;

                case 12:
                    return Color.green;

                default:
                    return rig.playerColor;
            }
        }
    }
}
