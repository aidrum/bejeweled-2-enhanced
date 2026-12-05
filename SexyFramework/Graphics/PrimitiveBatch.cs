using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Sexy
{
    public/*internal*/ class PrimitiveBatch : IDisposable
    {
        public PrimitiveBatch(GraphicsDevice graphicsDevice)
        {
            if (graphicsDevice == null)
            {
                throw new ArgumentNullException("graphicsDevice");
            }
            device = graphicsDevice;
            basicEffect = new BasicEffect(graphicsDevice);
            basicEffect.VertexColorEnabled = true;
            basicEffect.LightingEnabled = false;
            basicEffect.FogEnabled = false;
        }

        public void SetupMatrices()
        {
            ScreenScales s = GlobalStaticVars.gSexyAppBase.mScreenScales;
            float offsetX1 = (s.mTransX
                * (float)Constants.ScreenHeight / device.PresentationParameters.BackBufferHeight);
            float offsetY1 = (s.mTransY
                * (float)Constants.ScreenWidth / device.PresentationParameters.BackBufferWidth);
            float offsetX2 = (device.PresentationParameters.BackBufferWidth / s.mScaleFactor) - Constants.ScreenWidth
                - offsetX1;
            float offsetY2 = (device.PresentationParameters.BackBufferHeight / s.mScaleFactor) - Constants.ScreenHeight
                - offsetY1;
            basicEffect.View = Matrix.CreateOrthographicOffCenter(0f - offsetX1,
                Constants.ScreenWidth + offsetX2/*(float)this.device.PresentationParameters.BackBufferWidth*/,
                Constants.ScreenHeight + offsetY2/*(float)this.device.PresentationParameters.BackBufferHeight*/,
                0f - offsetY1, 0f, 1f);
            screenWidth = device.PresentationParameters.BackBufferWidth;
            screenHeight = device.PresentationParameters.BackBufferHeight;
        }

        public void SetupMatrices(int width, int height)
        {
            basicEffect.View = Matrix.CreateOrthographicOffCenter(0f, width, height, 0f, 0f, 1f);
            screenWidth = width;
            screenHeight = height;
        }

        public bool UseArtworkOverrides = true;

        public void Draw(Image img, TRect destination, TRect source, Color colour, bool extraOffset, bool sourceOffsetsUsed)
        {
            Matrix? matrix = default(Matrix?);
            Draw(img, destination, source, ref matrix, Vector2.Zero, colour, extraOffset, sourceOffsetsUsed, PrimitiveBatchEffects.None);
        }

        public void Draw(Image img, TRect destination, TRect source, Color colour, bool extraOffset, bool sourceOffsetsUsed, PrimitiveBatchEffects effects)
        {
            Matrix? matrix = default(Matrix?);
            Draw(img, destination, source, ref matrix, Vector2.Zero, colour, extraOffset, sourceOffsetsUsed, effects);
        }

        public void Draw(Image img, TRect destination, TRect source, ref Matrix transform, Vector2 center, Color colour, bool extraOffset, bool sourceOffsetsUsed)
        {
            Matrix? matrix = new Matrix?(transform);
            Draw(img, destination, source, ref matrix, center, colour, extraOffset, sourceOffsetsUsed, PrimitiveBatchEffects.None);
        }

        public void DrawRotatedScaled(Image img, TRect destination, TRect source, Vector2 center, float rotation, Vector2 scale, Color colour, bool extraOffset, bool sourceOffsetsUsed, PrimitiveBatchEffects effects)
        {
            Matrix? matrix = new Matrix?(Matrix.CreateTranslation((float)(-OffsetX), (float)(-OffsetY), 0f) * Matrix.CreateScale(scale.X, scale.Y, 1f) * Matrix.CreateRotationZ(rotation) * Matrix.CreateTranslation(destination.mX, destination.mY, 0f));
            destination.mX = 0;
            destination.mY = 0;
            destination.mWidth = source.mWidth;
            destination.mHeight = source.mHeight;
            Draw(img, destination, source, ref matrix, center, colour, false, sourceOffsetsUsed, effects);
        }

        public void Draw(Image img, TRect destination, TRect source, ref Matrix? transform, Vector2 center, Color colour, bool extraOffset, bool sourceOffsetsUsed, PrimitiveBatchEffects effects)
        {
            if (destination.IsEmpty)
            {
                return;
            }
            // A per-draw transform is applied first, then the Graphics transform stack (BaseTransform);
            // replacing the base dropped pushed transforms such as the board zoom.
            if (transform != null)
            {
                Matrix value = transform.Value;
                value.M41 += value.M11 * -center.X + value.M21 * -center.Y;
                value.M42 += value.M12 * -center.X + value.M22 * -center.Y;
                Transform = mHasBaseTransform ? value * BaseTransform : value;
                mHasTransform = true;
            }
            else
            {
                Transform = BaseTransform;
                mHasTransform = mHasBaseTransform;
            }
            Image original = img;
            img = img.ResolveArtwork(UseArtworkOverrides);
            Texture = img;
            EnsureRoom(4, 6);
            vertex.Color = colour;
            if (extraOffset)
            {
                destination.mX -= OffsetX;
                destination.mY -= OffsetY;
            }
            if (sourceOffsetsUsed)
            {
                // Image-relative source rect -> atlas coordinates.
                source.mX += original.mS;
                source.mY += original.mT;
            }
            bool flag = effects == PrimitiveBatchEffects.MirrorHorizontally;
            bool flag2 = effects == PrimitiveBatchEffects.MirrorVertically;
            float y = img.TextureV(source.mY - original.mT + (flag2 ? source.mHeight : 0));
            float y2 = img.TextureV(source.mY - original.mT + (flag2 ? 0 : source.mHeight));
            float x = img.TextureU(source.mX - original.mS + (flag ? source.mWidth : 0));
            float x2 = img.TextureU(source.mX - original.mS + (flag ? 0 : source.mWidth));
            float z = 0f;
            vertex.Position = new Vector3(destination.mX, destination.mY, z);
            vertex.TextureCoordinate = new Vector2(x, y);
            //vertex.Position.X = destination.mX;
            //vertex.Position.Y = destination.mY;
            //vertex.Position.Z = z;
            //vertex.TextureCoordinate.X = x;
            //vertex.TextureCoordinate.Y = y;
            AddVertex(ref vertex);
            short num = (short)(positionInBuffer - 1);
            vertex.Position = new Vector3(destination.mX + destination.mWidth, destination.mY, z);
            vertex.TextureCoordinate = new Vector2(x2, y);
            //vertex.Position.X = destination.mX + destination.mWidth;
            //vertex.Position.Y = destination.mY;
            //vertex.TextureCoordinate.X = x2;
            AddVertex(ref vertex);
            short num2 = (short)(positionInBuffer - 1);
            vertex.Position = new Vector3(destination.mX, destination.mY + destination.mHeight, z);
            vertex.TextureCoordinate = new Vector2(x, y2);
            //vertex.Position.X = destination.mX;
            //vertex.Position.Y = destination.mY + destination.mHeight;
            //vertex.TextureCoordinate.X = x;
            //vertex.TextureCoordinate.Y = y2;
            AddVertex(ref vertex);
            short num3 = (short)(positionInBuffer - 1);
            vertex.Position = new Vector3(destination.mX + destination.mWidth, destination.mY + destination.mHeight, z);
            vertex.TextureCoordinate = new Vector2(x2, y2);
            //vertex.Position.X = destination.mX + destination.mWidth;
            //vertex.Position.Y = destination.mY + destination.mHeight;
            //vertex.TextureCoordinate.X = x2;
            AddVertex(ref vertex);
            short num4 = (short)(positionInBuffer - 1);
            if (positionInIndexBuffer + 6 >= indices.Length)
            {
                Flush();
            }
            indices[positionInIndexBuffer++] = num;
            indices[positionInIndexBuffer++] = num2;
            indices[positionInIndexBuffer++] = num3;
            indices[positionInIndexBuffer++] = num2;
            indices[positionInIndexBuffer++] = num4;
            indices[positionInIndexBuffer++] = num3;
            primitiveCount += 2;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing && !isDisposed)
            {
                if (basicEffect != null)
                {
                    basicEffect.Dispose();
                }
                isDisposed = true;
            }
        }

        public void Restart()
        {
            Begin(primitiveType, OffsetX, OffsetY, mHasBaseTransform ? new Matrix?(BaseTransform) : null, Texture, lastUsedSamplerState);
        }

        public void Begin(PrimitiveType primitiveType, int offsetX, int offsetY, Matrix? transform, Image texture, SamplerState st)
        {
            GlobalStaticVars.g.GraphicsDevice.RasterizerState = rasterizerState;
            if (hasBegun)
            {
                throw new InvalidOperationException("End must be called before Begin can be called again.");
            }
            if (screenWidth != device.PresentationParameters.BackBufferWidth || screenHeight != device.PresentationParameters.BackBufferHeight)
            {
                //this.SetupMatrices();	// Causing problem in ReanimatorCache rendering
            }
            if (primitiveType == PrimitiveType.LineStrip || primitiveType == PrimitiveType.TriangleStrip)
            {
                throw new NotSupportedException("The specified primitiveType is not supported by PrimitiveBatch.");
            }
            hasBegun = true;
            lastUsedSamplerState = st;
            if (st != null)
            {
                device.SamplerStates[0] = st;
            }
            this.primitiveType = primitiveType;
            numVertsPerPrimitive = PrimitiveBatch.NumVertsPerPrimitive(primitiveType);
            Texture = texture;
            OffsetX = offsetX;
            OffsetY = offsetY;
            SetBaseTransform(transform);
            basicEffect.CurrentTechnique.Passes[0].Apply();
        }

        public void AddTriVertices(TriVertex[,] vertices, int triangleCount, Color? theColor)
        {
            for (int i = 0; i < triangleCount; i++)
            {
                EnsureRoom(3, 3);
                for (int j = 0; j < 3; j++)
                {
                    if (theColor != null)
                    {
                        vertices[i, j].color = theColor.Value;
                    }
                    AddVertex(ref vertices[i, j].mVert);
                    indices[positionInIndexBuffer++] = (short)(positionInBuffer - 1);
                }
                primitiveCount++;
            }
        }

        public void AddVertex(Vector2 vertex, Color color)
        {
            if (!hasBegun)
            {
                throw new InvalidOperationException("Begin must be called before AddVertex can be called.");
            }
            bool flag = positionInBuffer % numVertsPerPrimitive == 0;
            if (flag && positionInBuffer + numVertsPerPrimitive >= VerticesLength)
            {
                Flush();
            }
            vertex.X += OffsetX;
            vertex.Y += OffsetY;
            if (mHasTransform)
            {
                Vector2.Transform(ref vertex, ref Transform, out vertex);
            }
            if (ZeroAlpha)
            {
                color.A = 0;
            }
            if (texture == null)
            {
                vertices[positionInBuffer].Position = new Vector3(vertex.X, vertex.Y, 0f);
                vertices[positionInBuffer].Color = color;
            }
            else
            {
                texturedVertices[positionInBuffer].Position = new Vector3(vertex.X, vertex.Y, 0f);
                texturedVertices[positionInBuffer].Color = color;
                texturedVertices[positionInBuffer].TextureCoordinate = Vector2.Zero;
            }
            positionInBuffer++;
        }

        public void AddVertex(ref VertexPositionColorTexture vertex)
        {
            if (!hasBegun)
            {
                throw new InvalidOperationException("Begin must be called before AddVertex can be called.");
            }
            bool flag = positionInBuffer % numVertsPerPrimitive == 0;
            if (flag && positionInBuffer + numVertsPerPrimitive >= VerticesLength)
            {
                Flush();
            }
            /* 
             * Due to an unprecedented BUG in armeabi architecture, the following workaround is used:
             * Otherwise, SIGBUS(BUS_ADRALN) will happen when accessing something like <code>vertex.Position.X</code>
             * This also changed the logic in void [this].Draw()(Image, TRect, TRect, ref Matrix?, Vector2, Color, bool, bool, PrimitiveBatchEffects).
            */
            // #Arch: armeabi
            var aVertex = vertex.Position;
            aVertex.X = aVertex.X + OffsetX;
            aVertex.Y = aVertex.Y + OffsetY;
            // #Arch: other
            //vertex.Position.X = vertex.Position.X + OffsetX;
            //vertex.Position.Y = vertex.Position.Y + OffsetY;
            // #/Arch
            if (mHasTransform)
            {
                // #Arch: armeabi
                Vector3.Transform(ref aVertex, ref Transform, out aVertex);
                // #Arch: other
                //Vector3.Transform(ref vertex.Position, ref Transform, out vertex.Position);
                // #/Arch
            }
            // No -0.5 shift: that was Direct3D 9's texel-centre correction. Under OpenGL it made every
            // pixel sample between two texels, and image edges blended with the atlas gap (1px seams).
            vertex.Position = aVertex;
            Color aColor = vertex.Color;
            if (ZeroAlpha)
            {
                aColor.A = 0;
            }
            if (texture == null)
            {
                vertices[positionInBuffer].Position = vertex.Position;
                vertices[positionInBuffer].Color = aColor;
            }
            else
            {
                texturedVertices[positionInBuffer] = vertex;
                texturedVertices[positionInBuffer].Color = aColor;
            }
            positionInBuffer++;
        }

        private int VerticesLength
        {
            get
            {
                if (texture != null)
                {
                    return texturedVertices.Length;
                }
                return vertices.Length;
            }
        }

        public void End()
        {
            if (!hasBegun)
            {
                throw new InvalidOperationException("Begin must be called before End can be called.");
            }
            Flush();
            hasBegun = false;
        }

        /// <summary>Flushes first if the next primitive would not fit, so it is never split across a flush.</summary>
        private void EnsureRoom(int theVerts, int theIndices)
        {
            if (positionInBuffer + theVerts >= VerticesLength || positionInIndexBuffer + theIndices >= indices.Length)
            {
                Flush();
            }
        }

        private void Flush()
        {
            if (!hasBegun)
            {
                throw new InvalidOperationException("Begin must be called before Flush can be called.");
            }
            if (positionInBuffer == 0)
            {
                return;
            }
            if (texture == null)
            {
                device.DrawUserIndexedPrimitives<VertexPositionColor>(primitiveType, vertices, 0, positionInBuffer, indices, 0, primitiveCount);
            }
            else
            {
                device.DrawUserIndexedPrimitives<VertexPositionColorTexture>(primitiveType, texturedVertices, 0, positionInBuffer, indices, 0, primitiveCount);
            }
            positionInBuffer = 0;
            positionInIndexBuffer = 0;
            primitiveCount = 0;
        }

        public bool HasBegun
        {
            get
            {
                return hasBegun;
            }
        }

        // Optional host presentation filter. UVs remain those of the source;
        // a replacement must retain the complete texture's physical size.
        public static Func<Image, Image> TextureResolver;
        public Image Texture
        {
            get
            {
                return texture;
            }
            set
            {
                if(value != null && TextureResolver != null)value=TextureResolver(value);
                if (texture == null && value == null)
                {
                    return;
                }
                if (texture != null && value != null && texture.Texture == value.Texture)
                {
                    return;
                }
                Flush();
                texture = value;
                if (texture != null)
                {
                    basicEffect.TextureEnabled = true;
                    basicEffect.Texture = texture.Texture;
                }
                else
                {
                    basicEffect.TextureEnabled = false;
                    basicEffect.Texture = null;
                }
                basicEffect.CurrentTechnique.Passes[0].Apply();
            }
        }

        private static int NumVertsPerPrimitive(PrimitiveType primitive)
        {
            switch (primitive)
            {
            case PrimitiveType.TriangleList:
                return 3;
            case PrimitiveType.LineList:
                return 2;
            }
            throw new InvalidOperationException("primitive is not valid");
        }

        private const float farZPlane = 1f;

        private VertexPositionColor[] vertices = new VertexPositionColor[1024];

        private VertexPositionColorTexture[] texturedVertices = new VertexPositionColorTexture[16384];

        private short[] indices = new short[16384];

        private int positionInBuffer;

        private int positionInIndexBuffer;

        public int primitiveCount;

        private BasicEffect basicEffect;

        private GraphicsDevice device;

        private PrimitiveType primitiveType;

        private int numVertsPerPrimitive;

        private bool hasBegun;

        private bool isDisposed;

        private Image texture;

        public int OffsetX;

        public int OffsetY;

        public Matrix Transform;

        /// <summary>Additive drawing on the back buffer: vertices get alpha 0 (see Graphics.ApplyBlend).</summary>
        public bool ZeroAlpha;

        /// <summary>The Graphics transform stack top the batch draws under (identity when the stack is empty).</summary>
        public Matrix BaseTransform = Matrix.Identity;

        private bool mHasBaseTransform;

        public void SetBaseTransform(Matrix? theTransform)
        {
            mHasBaseTransform = theTransform != null;
            BaseTransform = theTransform ?? Matrix.Identity;
            Transform = BaseTransform;
            mHasTransform = mHasBaseTransform;
        }

        private int screenWidth;

        private int screenHeight;

        private bool mHasTransform = true;

        private SamplerState lastUsedSamplerState;

        private VertexPositionColorTexture vertex = new VertexPositionColorTexture(default(Vector3), default(Color), default(Vector2));

        private Matrix t;

        private RasterizerState rasterizerState = new RasterizerState
        {
            CullMode = CullMode.None
        };
    }

    [Flags]
    public/*internal*/ enum PrimitiveBatchEffects
    {
        None = 0,
        MirrorVertically = 1,
        MirrorHorizontally = 2
    }
}
