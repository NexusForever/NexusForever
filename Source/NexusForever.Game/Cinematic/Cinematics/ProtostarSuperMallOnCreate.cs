using System.Numerics;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Static.Cinematic;
using NexusForever.Game.Static.Entity;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Message.Model.Cinematic;

namespace NexusForever.Game.Cinematic.Cinematics
{
    public class ProtostarSuperMallOnCreate : CinematicBase, IProtostarSuperMallOnCreate
    {
        private const uint ActorCamera          = 70627;
        private const uint ActorPhineasRotostar = 70628;
        private const uint ActorOverlays        = 70629;
        private const uint ActorChua            = 72402;
        private const uint ActorLights          = 72403;
        private const uint ActorFemale          = 72404;
        private const uint ActorFX              = 72405;
        private const uint ActorProps           = 72406;
        private const uint ActorBot             = 72467;

        protected override void Setup()
        {
            Duration          = 39133;
            InitialFlags      = CinematicFlags.EndImmediate | CinematicFlags.Unknown2 | CinematicFlags.NotifyServer;
            InitialCancelMode = CancelType.EndImmediate;
            CinematicId       = 0;

            StartTransition = new Transition(0, CameraAddFlags.AddCamera, 2, 1000, 0, 1000);
            EndTransition   = new Transition(38133, CameraAddFlags.WhiteOut, 0);

            SetupActors();
            SetupKeyframes();
            SetupTexts();
            SetupCamera();
        }

        private void SetupActors()
        {
            var position = new Position(new Vector3(464.316f, -908.0902f, 278.191f));

            IActor cameraActor = new Actor(ActorCamera, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 3.141593f, position);
            AddActor(cameraActor,
            [
                new VisualEffect(45237)
            ]);

            IActor actorPhineasRotostar = new Actor(ActorPhineasRotostar, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 3.141593f, position);
            AddActor(actorPhineasRotostar,
            [
                new VisualEffect(45237)
            ]);

            IActor actorOverlays = new Actor(ActorOverlays, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 3.141593f, position);
            AddActor(actorOverlays,
            [
                new VisualEffect(45237)
            ]);

            IActor actorChua = new Actor(ActorChua, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 3.141593f, position);
            AddActor(actorChua,
            [
                new VisualEffect(45237)
            ]);

            IActor actorLights = new Actor(ActorLights, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 3.141593f, position);
            AddActor(actorLights,
            [
                new VisualEffect(45237)
            ]);

            IActor actorFemale = new Actor(ActorFemale, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 3.141593f, position);
            AddActor(actorFemale,
            [
                new VisualEffect(45237)
            ]);

            IActor actorFX = new Actor(ActorFX, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 3.141593f, position);
            AddActor(actorFX,
            [
                new VisualEffect(45237)
            ]);

            IActor actorProps = new Actor(ActorProps, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 3.141593f, position);
            AddActor(actorProps,
            [
                new VisualEffect(45237)
            ]);

            IActor actorBot = new Actor(ActorBot, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 3.141593f, position);
            AddActor(actorBot,
            [
                new VisualEffect(45237)
            ]);
        }

        private void SetupKeyframes()
        {
            Keyframes.AddRange(
            [
                new VisualEffect(21853, Player.Guid),
                new VisualEffect(48773, Player.Guid),
                new FlagsKeyframe(0, 0x1FEFF),
                new FlagsKeyframe(17133, 0x3FFFF),
                new FlagsKeyframe(21300, 0x1FEFF),
                new FlagsKeyframe(25967, 0x3FFFF),
                new FlagsKeyframe(30400, 0x3FEFF),
                new VisualEffect(48767, Player.Guid, duration: 10567),
                new VisualEffect(48570, Player.Guid, delay: 10567, duration: 10733),
                new VisualEffect(48767, Player.Guid, delay: 21300, duration: 4667),
                new VisualEffect(48570, Player.Guid, delay: 25967, duration: 4400),
                new VisualEffect(48767, Player.Guid, delay: 30367)
            ]);
        }

        private void SetupTexts()
        {
            AddText(741162, 2300, 5600);
            AddText(741163, 5700, 11400);
            AddText(741164, 12400, 16900);
            AddText(741165, 17000, 20100);
            AddText(741166, 20200, 21200);
            AddText(741167, 21300, 22033);
            AddText(741168, 22067, 25933);
            AddText(741169, 25967, 30500);
            AddText(741170, 30600, 33900);
            AddText(741171, 34000, 38600);
        }

        private void SetupCamera()
        {
            ICamera camera = new Camera(GetActor(ActorCamera), 7, 0, true, 0);
            camera.AddAttach(10567, 8);
            camera.AddTransition(10567, 3, 500, 200, 500);
            camera.AddAttach(17133, 9);
            camera.AddTransition(17133, 0);
            camera.AddAttach(20200, 10);
            camera.AddTransition(20200, 0);
            camera.AddAttach(21300, 11);
            camera.AddTransition(21300, 0);
            camera.AddAttach(22067, 12);
            camera.AddTransition(22067, 0);
            camera.AddAttach(25967, 13);
            camera.AddTransition(25967, 0);
            camera.AddAttach(30400, 14);
            camera.AddTransition(30400, 0);
            AddCamera(camera);
        }

        protected override void Play()
        {
            base.Play();

            Player.Session.EnqueueMessageEncrypted(new ServerCinematicTransitionDurationSet
            {
                Type          = ScaleTransitionType.StartMinimized,
                DurationStart = 1500,
                DurationMid   = 0,
                DurationEnd   = 1500
            });

            foreach (IKeyframeAction keyframe in Keyframes)
                keyframe.Send(Player.Session);
        }
    }
}
